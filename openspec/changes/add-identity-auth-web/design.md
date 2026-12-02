## Context

Veja `proposal.md` para a motivação de produto e os limites de escopo. Tecnicamente, partimos de dois blocos já existentes na branch `feat/auth-web` (derivada de `feat/auth`):

1. **Back-end (`apps/api`)**: o módulo `Identity` já implementa cadastro (`AUTH-01`), login (`AUTH-03`), refresh rotativo com detecção de reuso (`AUTH-04`, `RN-AUTH-04`), logout com corte imediato via validação de `sid` no banco (`AUTH-05`, `RN-AUTH-09`), troca de senha logado (`AUTH-09`), RBAC avaliado em tempo real (`GET /api/v1/auth/me` e `GET /api/v1/auth/me/menus`, `RN-AUTH-10`) e o script idempotente `apps/api/scripts/sql/grant-system-administrator.sql`. Ainda **não** existem os endpoints de recuperação de senha (`AUTH-06`, `AUTH-07`), política CORS/proxy para o navegador local nem verificação explícita anti-CSRF nas rotas que usam o cookie `nosu_rt`.
2. **Front-end Mobile Web (`apps/app` + `packages/api-client`)**: o esqueleto Expo Router possui rotas `(auth)`, `(onboarding)` e `(app)`, mas `SignInScreen`, `SignUpScreen` e `ForgotPasswordScreen` apenas navegam localmente; `createNosuApiClient` não envia `credentials: 'include'` nem trata `401`; `useSessionStore` não controla fase de inicialização, expiração, privilégios nem limpeza do `QueryClient`; `.env.example` aponta para a porta incorreta (`5000` em vez de `5189`) e `vercel.json` ainda não define `Content-Security-Policy`, cabeçalhos anti-clickjacking nem o rewrite `/api/:path*`.

## Goals / Non-Goals

**Goals:**

- Fechar o ciclo completo de autenticação e recuperação de senha ponta a ponta em mobile web (`360 px+`) sem introduzir bibliotecas pesadas ou abstrações desnecessárias.
- Blindar a sessão pós-acesso contra roubo de token (XSS), requisição forjada entre origens/subdomínios (CSRF), enumeração de contas, corrida de rotação entre abas e vazamento de dados em memória/cache após logout.
- Preservar latência baixa (`P95 < 300 ms` nas operações de sessão e hidratação — `RNF-09`) e zero _flash_ de conteúdo privado antes da resolução da sessão.
- Disponibilizar em `(app)/index.tsx` uma tela branca temporária de diagnóstico pós-login para comprovar em tempo real expiração, renovação, corte de acesso e privilégios máximos (`SystemAdministrator`).

**Non-Goals:**

- Implementar motores complexos de autorização no cliente (ex.: CASL/ABAC) — o servidor continua sendo a fonte autoritativa (`RN-PERM-02`).
- Ativar o fluxo de criação/seleção de residência em `(onboarding)` (depende do módulo `Households`).
- Suportar envio de refresh token no corpo JSON para builds nativos Android/iOS (`expo-secure-store` permanece isolado para fase nativa futura).

## Decisions

### 1. Recuperação de senha com tabela dedicada `identity.password_reset_tokens` e consumo atômico

- **Escolha**: criar a entidade `PasswordResetToken` mapeada para `identity.password_reset_tokens`:
  - `id uuid not null` (`pk_password_reset_tokens`, gerado com `Guid.CreateVersion7()`);
  - `user_id uuid not null` (`fk_password_reset_tokens_users_user_id`, `ON DELETE CASCADE`);
  - `token_hash varchar(64) not null` (`uq_password_reset_tokens_token_hash`);
  - `created_at timestamptz not null`, `expires_at timestamptz not null` (`utcNow + 1h` — `RN-AUTH-05`), `used_at timestamptz null`, `revoked_at timestamptz null`;
  - índice `ix_password_reset_tokens_user_id_expires_at`.
- **Geração e armazenamento**: 32 bytes criptograficamente aleatórios (`RandomNumberGenerator.GetBytes(32)`) codificados em Base64Url para o link; no banco grava-se apenas o hash SHA-256 (mesmo padrão de `RefreshTokenGenerator`, adequado para segredos de alta entropia uniforme, enquanto a nova senha usa Argon2id).
- **Mitigação de enumeração (`RN-AUTH-06`)**: em `POST /api/v1/auth/forgot-password`, quando o e-mail não existe ou pertence a conta inativa/excluída, o handler executa o cálculo de hash SHA-256 fantasma e responde o mesmo `202 Accepted` sem gravar o e-mail inexistente em `security_events`. Quando a conta está ativa, revoga tokens pendentes anteriores daquela conta (`revoked_at = utcNow`), grava o novo token, registra `PasswordResetRequested` e envia o e-mail.
- **Ordem segura em `POST /api/v1/auth/reset-password`**:
  1. Validar formato e `PasswordPolicy` (`RN-AUTH-02`) + `CommonPasswordList` **antes** de consumir o token, para que um erro de digitação da nova senha não inutilize o link de uso único.
  2. Em transação única: consumir o token atomicamente (`ExecuteUpdateAsync` marcando `used_at = utcNow` somente onde `used_at IS NULL AND revoked_at IS NULL AND expires_at > utcNow`), atualizar o hash Argon2id da senha via `IIdentityUserService` (zerando `AccessFailedCount` e `LockoutEnd`), revogar **todas** as sessões ativas do usuário (`RevokeAllSessionsAsync` com `SessionRevocationReason.PasswordReset` — `RN-AUTH-07`) e gravar `PasswordResetCompleted` (+ `SessionsRevoked`).
- **Alternativas consideradas**:
  - _Tokens stateless via `UserManager.GeneratePasswordResetTokenAsync` (DataProtection)_: descartado porque exige chaves DataProtection compartilhadas no Cloud Run scale-to-zero e não oferece invalidação individual limpa de links anteriores nem garantia simples de consumo atômico contra corrida concorrente.

### 2. Envio resiliente de e-mail (`IEmailSender` + Resend HTTP + modo seguro de desenvolvimento)

- **Escolha**: definir `IPasswordResetEmailSender` (ou `IEmailSender` no módulo `Identity`) implementado na camada `Infrastructure` com `HttpClient` + `Microsoft.Extensions.Http.Resilience` (timeout por tentativa de 5 s, retry exponencial com _jitter_ para falhas transitórias `5xx`/`429` e circuit breaker — `AGENTS.md` Seção 7.3) integrando a API HTTPS do **Resend** (`POST https://api.resend.com/emails`, segredo `Email:ResendApiKey`).
- O link enviado usa `Auth:FrontendBaseUrl` (ex.: `http://localhost:8081` em dev, `https://<dominio>` em prod) no formato `<FrontendBaseUrl>/reset-password?token=<rawToken>`.
- **Privacidade em dev e testes**: nenhum logger registra destinatário em falha anônima nem jamais registra `rawToken` ou a URL completa (`AGENTS.md` Seção 7.2). Em testes de integração, a `IdentityApiFactory` injeta um coletor em memória (`TestPasswordResetEmailSink`) para inspecionar o token emitido e testar o ciclo completo no Neon Postgres. Em desenvolvimento local sem `ResendApiKey`, um adaptador local opcional grava apenas em pasta ignorada pelo Git (`.local/dev-emails/`), mantendo stdout/logs 100% limpos.
- **Alternativas consideradas**:
  - _Logar o link de recuperação no console em Development_: descartado por violar frontalmente a regra inviolável de nunca logar códigos/tokens de recuperação (`AGENTS.md` Seção 7.2).

### 3. Topologia Same-Origin (Metro Proxy em Dev + Vercel Rewrite em Prod) e Defesa Anti-CSRF

- **Escolha**:
  - **Produção (`apps/app/vercel.json`)**: adicionar rewrite `/api/:path*` para a URL do Cloud Run e usar `EXPO_PUBLIC_API_URL=""` (relativo à mesma origem), garantindo que o cookie `nosu_rt` (`HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`) opere como _first-party_ em navegadores móveis restritivos (Safari iOS / Chrome Android).
  - **Desenvolvimento (`apps/app/metro.config.js` + `Nosu.Api`)**: configurar proxy `/api` no servidor dev do Metro redirecionando para `http://localhost:5189` (porta padrão real do `Nosu.Api`), tornando o desenvolvimento mobile web _same-origin_ igual à produção; adicionalmente, configurar CORS nomeado restrito em `Development` (`Cors:AllowedOrigins`, ex.: `http://localhost:8081`, com `AllowCredentials()`, cabeçalhos `Authorization`, `Content-Type`, `X-Nosu-Client`, `X-Correlation-Id`, nunca `*`) caso o desenvolvedor aponte `EXPO_PUBLIC_API_URL=http://localhost:5189`. Em `RefreshTokenCookie`, manter `Secure = true` (navegadores tratam `http://localhost` como contexto seguro para cookies `Secure`, preservando paridade com produção).
  - **Filtro Anti-CSRF em rotas de cookie (`POST /api/v1/auth/refresh` e `POST /api/v1/auth/logout`)**: `SameSite=Strict` bloqueia sites externos, mas considera subdomínios irmãos do mesmo domínio registrável como _same-site_. Por defesa em profundidade, um `EndpointFilter` nessas duas rotas exige:
    1. Cabeçalho `X-Nosu-Client: web` (impede CSRF via formulários HTML ou requisições simples sem preflight CORS);
    2. Quando o cabeçalho `Origin` estiver presente, correspondência exata com a própria origem da requisição ou com `Auth:AllowedOrigins` configuradas, respondendo `403 ProblemDetails` (`Identity.Auth.CsrfValidationFailed`) sem tocar na sessão legítima.
  - **Cabeçalhos de segurança web**: adicionar `X-Frame-Options: DENY` em `UseNosuSecurityHeaders()` na API e configurar em `apps/app/vercel.json` `Content-Security-Policy` (`default-src 'self'; connect-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; script-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'`), `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin` e `Permissions-Policy`.

### 4. Coordenação de sessão em memória: Single-Flight + `navigator.locks` + `BroadcastChannel`

- **Escolha**: manter a arquitetura enxuta sobre `openapi-fetch` + `zustand` + APIs nativas da Web (zero dependências externas novas):
  - **`@nosu/api-client`**: estender `NosuApiClientOptions` com `credentials?: RequestCredentials` (padrão `'include'` no app web), envio automático de `X-Nosu-Client: web` e um orquestrador opcional `onUnauthorizedRefresh?: () => Promise<string | null>`. Para evitar recursão infinita, chamadas para `/api/v1/auth/login`, `/register`, `/refresh`, `/logout`, `/forgot-password` e `/reset-password` nunca disparam auto-refresh, e cada requisição original recebe marcação interna (`X-Nosu-Retry-Attempt` removida antes do envio ou `WeakSet<Request>`) garantindo no máximo **1** repetição com clone seguro da `Request` original.
  - **Single-flight na aba + serialização entre abas sem trafegar tokens**:
    1. Na mesma aba, `refreshSessionSingleFlight()` reutiliza uma única `Promise` em voo para todas as chamadas que receberem `401` simultaneamente.
    2. Entre abas do mesmo navegador, envolve a chamada `POST /api/v1/auth/refresh` em `navigator.locks.request('nosu:auth:refresh', ...)` (com fallback direto quando `navigator.locks` não existir, como no ambiente Jest). Quando a Aba A conclui o refresh dentro do lock, o navegador já atualiza o cookie `nosu_rt` no jar compartilhado antes de liberar o lock; assim, a Aba B entra no lock já enviando o **novo** cookie rotacionado, eliminando falsos positivos de `RefreshTokenReuseDetected` (`RN-AUTH-04`) **sem jamais enviar tokens por `BroadcastChannel` ou `localStorage`**.
  - **Teardown pós-acesso (`teardownSession`)**: acionado no logout explícito, em falha `401` do refresh ou antes de novo login; executa atomicamente `useSessionStore.getState().clearSession()`, `queryClient.clear()` e publica `{ type: 'SESSION_CLEARED' }` em `BroadcastChannel('nosu:auth')`, desconectando todas as abas abertas instantaneamente.

### 5. Hidratação RBAC, Guardas de Rota e Privilégios Enxutos

- **Escolha**:
  - `useSessionStore` passa a armazenar em memória: `phase: 'initializing' | 'authenticated' | 'unauthenticated'`, `accessToken`, `accessTokenExpiresAt`, `user` (`CurrentUserResponse` com `roles` e `permissions`), `menus` (`MenuItemResponse[]`), `activeHouseholdId` e `sessionEvents` (buffer circular em memória de até 50 entradas sanitizadas para diagnóstico).
  - No boot (`app/_layout.tsx`), `useAuthBootstrap` executa uma única vez: chama `refreshSessionSingleFlight()` → se obtiver token, busca em paralelo `GET /api/v1/auth/me` e `GET /api/v1/auth/me/menus`, grava na store e muda `phase` para `'authenticated'`; caso contrário, muda para `'unauthenticated'`. Enquanto `phase === 'initializing'`, `RootLayout` renderiza apenas uma tela limpa de inicialização (nenhuma rota de `(app)` é montada antes da decisão).
  - Guardas:
    - `app/(app)/_layout.tsx` e `app/(onboarding)/_layout.tsx`: redirecionam para `/sign-in` quando `phase === 'unauthenticated'`.
    - `app/(auth)/_layout.tsx`: redireciona para `/` (`(app)/index.tsx`) quando `phase === 'authenticated'`.
    - O redirecionamento automático para `(onboarding)` fica desativado até existir o módulo `Households`.
  - Privilégios: hooks leves `useHasRole(code)` e `useHasPermission(code)` sobre `user.roles` e `user.permissions`, destacando `SystemAdministrator` e filtrando itens de menu/rotas administrativas sem duplicar regras complexas de back-end.

### 6. Schemas Zod espelhando `PasswordPolicy`, higiene de URL e Tela Branca de Diagnóstico

- **Escolha**:
  - Criar `passwordPolicySchema` único em `apps/app/src/features/auth/schemas/passwordPolicySchema.ts` replicando fielmente `PasswordPolicy.cs` (`MinLength = 8`, `MaxLength = 128`, **sem `.trim()`**, regex Unicode `\p{Lu}`, `\p{Ll}`, `[0-9]`, caractere especial imprimível e rejeição de caracteres de controle/whitespaces diferentes de `' '`). Usado em `signUpSchema`, `resetPasswordSchema` e `changePasswordSchema`. Já `signInSchema` valida apenas e-mail (`trim()`, `<= 254`) e senha `.min(1).max(128)` sem `trim()`.
  - Criar `mapProblemDetailsToMessage` em `src/features/auth/utils/problemDetails.ts` mapeando todos os códigos `Identity.User.*`, `Identity.Password.*`, `Identity.Auth.*`, `RateLimit.Exceeded` e `Server.Failure` para chaves `pt-BR` em `src/locales/pt-BR/common.json`, incluindo extração por campo de `ProblemDetails.errors`.
  - Na rota `app/(auth)/reset-password.tsx`, capturar `token` da query string apenas na montagem em estado/ref volátil e remover imediatamente `?token=...` da barra de endereço (`router.setParams({ token: undefined })` / `window.history.replaceState`) para evitar vazamento em histórico, compartilhamento acidental de URL ou captura de tela.
  - Substituir temporariamente `app/(app)/index.tsx` por `SessionDiagnosticsScreen` (fundo branco `#FFFFFF`, sem `AppShell` lateral ruidoso ou com layout branco limpo responsivo `360 px+`), exibindo identidade, badges de papéis (`User`, `SystemAdministrator`), permissões, árvore de menus traduzida, contagem regressiva de `accessTokenExpiresAt`, verificação em tempo real de higiene (`localStorage`, `sessionStorage` e `document.cookie` sem tokens), log cronológico de eventos da sessão e botões de ação direta (_Renovar Sessão_, _Revalidar Privilégios_, _Alterar Senha_ e _Encerrar Sessão_).

## Risks / Trade-offs

- **[Duas abas fazendo refresh sequencial via `navigator.locks` geram duas rotações seguidas quando ambas acordam ao mesmo tempo]** → Custo de 1 chamada extra ocasional ao banco em troca de **jamais** trafegar `accessToken` por `BroadcastChannel` ou `localStorage` e evitar revogação por reuso. Aceitável e alinhado à meta `P95 < 300 ms`.
- **[Envio síncrono ao Resend em `forgot-password` pode variar o tempo de resposta entre conta existente e inexistente]** → Mitigado aplicando política resiliente com timeout curto e executando o envio após validação ou equalizando janela mínima em respostas públicas, mantendo rate limit estrito `auth` (`10 req/min` por IP) e sem expor status da conta no payload (`202 Accepted` fixo).
- **[CSP estrita na Vercel pode bloquear estilos inline gerados por React Native Web]** → `react-native-web` aplica estilos via `CSSStyleSheet`/atributos `style`, portanto `style-src 'self' 'unsafe-inline'` é mantido enquanto `script-src 'self'` permanece estrito (sem `'unsafe-inline'` e sem `'unsafe-eval'` no bundle exportado de produção), validado no build `expo export -p web`.
- **[Tela branca temporária substitui o Dashboard inicial de exemplo]** → O componente anterior `DashboardScreen` permanece preservado em `src/features/dashboard/` para ser reconectado quando os módulos `Households` e `Chores` entrarem em escopo, evitando retrabalho.

## Migration Plan

1. Gerar a migration aditiva `AddPasswordResetTokens` em `Nosu.Modules.Identity.Infrastructure` (`--context IdentityDbContext`) criando `identity.password_reset_tokens` e índices; nenhum dado existente é alterado.
2. Configurar variáveis opcionais/obrigatórias por ambiente:
   - Local (`user-secrets` / `.env.local`): `Auth:FrontendBaseUrl=http://localhost:8081`; `EXPO_PUBLIC_API_URL` vazia (usando proxy `/api` do Metro) ou `http://localhost:5189`.
   - Produção (Cloud Run + Secret Manager + Vercel): `nosu-prod-resend-api-key` → `Email__ResendApiKey`, `Auth__FrontendBaseUrl=https://<dominio>`, e rewrite `/api/:path*` em `vercel.json`.
3. Aplicar a migration no branch Neon correspondente usando a connection string **direta** (nunca no startup da API).
4. Exportar `apps/api/openapi/v1.json` atualizado e regenerar `packages/api-client/src/schema.gen.ts` no mesmo fluxo.
5. **Provisionamento para homologação final do usuário**: cadastrar a conta do usuário no ambiente conectado ao Neon e executar `apps/api/scripts/sql/grant-system-administrator.sql` para conceder `SystemAdministrator`, validando o login real e os privilégios máximos na tela branca de diagnóstico.
6. **Rollback**: reverter revisão do Cloud Run e deploy da Vercel; a tabela `identity.password_reset_tokens` é puramente aditiva e não afeta revisões anteriores.
