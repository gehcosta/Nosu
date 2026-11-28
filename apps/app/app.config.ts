import type { ConfigContext, ExpoConfig } from 'expo/config';

export default ({ config }: ConfigContext): ExpoConfig => ({
  ...config,
  name: 'Nōsu',
  slug: 'nosu',
  version: '0.1.0',
  orientation: 'portrait',
  scheme: 'nosu',
  userInterfaceStyle: 'automatic',
  web: {
    bundler: 'metro',
    output: 'single',
  },
  plugins: ['expo-router', 'expo-secure-store'],
  experiments: {
    typedRoutes: true,
  },
});
