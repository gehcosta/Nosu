const http = require('node:http');
const https = require('node:https');
const { getDefaultConfig } = require('expo/metro-config');
const { withNativeWind } = require('nativewind/metro');

const config = getDefaultConfig(__dirname);

const devApiTarget = (process.env.NOSU_DEV_API_ORIGIN || 'http://127.0.0.1:5189').replace(
  /\/+$/,
  '',
);

/**
 * Proxy same-origin `/api/*` -> API .NET local durante `expo start --web`,
 * espelhando o rewrite da Vercel em produção para manter cookies httpOnly SameSite=Strict
 * funcionando como first-party no navegador mobile/desktop.
 */
config.server = {
  ...config.server,
  enhanceMiddleware: (metroMiddleware) => (req, res, next) => {
    if (!req.url || !req.url.startsWith('/api/')) {
      return metroMiddleware(req, res, next);
    }

    const targetUrl = new URL(req.url, devApiTarget);
    const transport = targetUrl.protocol === 'https:' ? https : http;

    const proxyReq = transport.request(
      {
        protocol: targetUrl.protocol,
        hostname: targetUrl.hostname,
        port: targetUrl.port,
        path: `${targetUrl.pathname}${targetUrl.search}`,
        method: req.method,
        headers: {
          ...req.headers,
          host: targetUrl.host,
        },
      },
      (proxyRes) => {
        res.writeHead(proxyRes.statusCode || 502, proxyRes.headers);
        proxyRes.pipe(res, { end: true });
      },
    );

    proxyReq.on('error', () => {
      if (!res.headersSent) {
        res.writeHead(502, { 'Content-Type': 'application/problem+json' });
      }
      res.end(
        JSON.stringify({
          title: 'Server.UpstreamUnavailable',
          status: 502,
          detail: 'Local API server is unavailable.',
        }),
      );
    });

    req.pipe(proxyReq, { end: true });
    return undefined;
  },
};

module.exports = withNativeWind(config, { input: './global.css' });
