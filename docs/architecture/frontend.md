# Arquitetura — Front-end (Expo + React Native Web)

## Estratégia

Um **único código** em Expo/React Native:

- **Agora:** export web (`expo export -p web`) publicado na **Vercel**, responsivo e instalável como PWA.
- **Futuro:** builds Android/iOS via **EAS Build**, sem reescrita (ADR-0005).

## Stack

| Preocupação          | Escolha                                                                                 |
| -------------------- | --------------------------------------------------------------------------------------- |
| Framework            | Expo (SDK mais recente estável) + **Expo Router** (rotas por arquivo, deep linking)     |
| Linguagem            | TypeScript `strict`                                                                     |
| Estilo               | **NativeWind** (Tailwind para RN) + design tokens em `packages/ui`                      |
| Componentes          | Biblioteca própria em `packages/ui` (primitivas acessíveis, web + nativo)               |
| Estado do servidor   | **TanStack Query** (cache, invalidação, updates otimistas)                              |
| Estado local/UI      | **Zustand** (sessão, preferências, residência ativa)                                    |
| Formulários          | React Hook Form + **Zod**                                                               |
| Cliente HTTP         | Gerado do OpenAPI em `packages/api-client`                                              |
| i18n                 | i18next + react-i18next (pt-BR)                                                         |
| Datas                | `date-fns` + `date-fns-tz` (fuso da residência)                                         |
| Armazenamento seguro | Web: memória + cookie httpOnly; nativo: `expo-secure-store`                             |
| Ícones               | `lucide-react-native`                                                                   |
| Testes               | Jest + React Native Testing Library; Playwright (E2E web); Maestro (E2E nativo, futuro) |
| Qualidade            | ESLint (config Expo) + Prettier + `tsc --noEmit`                                        |

## Estrutura

```
apps/app/
├── app/                          # Rotas (Expo Router)
│   ├── _layout.tsx               # Providers globais (Query, i18n, tema, auth)
│   ├── (auth)/                   # Rotas públicas
│   │   ├── sign-in.tsx
│   │   ├── sign-up.tsx
│   │   └── forgot-password.tsx
│   ├── (onboarding)/             # Criar/entrar em residência
│   └── (app)/                    # Rotas autenticadas
│       ├── _layout.tsx           # Tabs (mobile) / sidebar (desktop)
│       ├── index.tsx             # Dashboard
│       ├── chores/
│       └── settings/
├── src/
│   ├── features/                 # Organização por funcionalidade
│   │   └── chores/
│   │       ├── components/
│   │       ├── hooks/            # useChoreOccurrences, useLikeOccurrence…
│   │       ├── schemas/          # Zod
│   │       └── index.ts
│   ├── components/               # Compartilhados do app (layout, feedback)
│   ├── lib/                      # api (instância do client), auth, i18n, query-client
│   ├── stores/                   # Zustand
│   ├── locales/pt-BR/            # Traduções
│   └── theme/
├── public/                       # Manifest PWA, ícones
├── app.config.ts
└── package.json
```

## Regras

1. **Rotas finas**: arquivos em `app/` só compõem telas; lógica fica em `src/features`.
2. **Nada de `fetch` solto**: toda chamada usa o `api-client` gerado + hooks do TanStack Query na feature.
3. **Chaves de query padronizadas** por feature (`choreKeys.list(householdId, filters)`).
4. **Updates otimistas** para curtidas e conclusão de tarefas (resposta imediata, rollback em erro).
5. **Mobile-first**: projetar para 360 px e expandir com breakpoints (`sm`, `md`, `lg`).
6. **Componentes multiplataforma**: usar primitivas RN (`View`, `Text`, `Pressable`); APIs exclusivas de web/nativo isoladas em arquivos `.web.tsx` / `.native.tsx`.
7. **Acessibilidade**: `accessibilityRole`/`accessibilityLabel` em todo elemento interativo; alvos ≥ 44 px.
8. **Textos sempre via i18n** — nenhuma string de UI hardcoded.

## Comunicação com a API

- Web (produção): a Vercel faz **rewrite** de `/api/:path*` para o Cloud Run e publica cabeçalhos de segurança (`Content-Security-Policy`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`), tornando a API _same-origin_ (cookies first-party, sem CORS complexo). Ver `security.md`.
- Web (desenvolvimento local): `metro.config.js` faz proxy de `/api/*` para a API local (`http://localhost:5189`), reproduzindo o mesmo comportamento _same-origin_ da produção com `credentials: 'include'` e cabeçalho anti-CSRF `X-Nosu-Client: web`.
- Renovação silenciosa: `@nosu/api-client` + coordenador de sessão usam _single-flight_ por aba e `navigator.locks` entre abas (evitando falso positivo de reuso de refresh token) e `BroadcastChannel` apenas para sinalizar encerramento de sessão (`queryClient.clear()` + limpeza da store).
- Nativo: chama a URL da API diretamente com `Authorization: Bearer`.
- URL base via variável `EXPO_PUBLIC_API_URL` (vazia na web _same-origin_).
