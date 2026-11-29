# AGENTS.md — apps/app (Expo + React Native Web)

Regras para trabalhar no front-end. Complementa o `AGENTS.md` da raiz. Referência completa: `docs/architecture/frontend.md`.

> **Status:** esqueleto base implementado (`app/`, `src/features/`, `src/lib/`, `src/stores/`, `src/locales/pt-BR/`, `packages/*`). Siga a estrutura abaixo ao evoluir funcionalidades.

## Estrutura

```
apps/app/
├── app/                # rotas Expo Router: (auth), (onboarding), (app)
├── src/features/<f>/   # components, hooks, schemas
├── src/components/     # compartilhados do app
├── src/lib/            # api-client, auth, i18n, query-client
├── src/stores/         # Zustand
├── src/locales/pt-BR/  # traduções
└── src/theme/
```

## Regras

1. **Multiplataforma sempre**: primitivas RN (`View`, `Text`, `Pressable`); código específico em `.web.tsx` / `.native.tsx`. Nada de elementos HTML diretos.
2. **Rotas finas**: arquivos em `app/` só montam telas a partir de `src/features`.
3. **Dados do servidor** apenas via `packages/api-client` (gerado — não editar) + TanStack Query. Sem `fetch` solto.
4. **Estado global** mínimo em Zustand (sessão, residência ativa, preferências).
5. **Formulários** com React Hook Form + Zod.
6. **Estilo** com NativeWind e tokens do tema; mobile-first (360 px) com breakpoints.
7. **i18n obrigatório**: nenhuma string de UI hardcoded; pt-BR em `src/locales/pt-BR`.
8. **Acessibilidade**: `accessibilityRole`/`accessibilityLabel`, alvos ≥ 44 px, contraste AA.
9. **Updates otimistas** para curtir/concluir; rollback e feedback em erro.
10. **Tokens**: access token em memória; nunca em `localStorage`. Nativo: `expo-secure-store`.
11. **Segurança e produção**: variáveis `EXPO_PUBLIC_*` são públicas no bundle (jamais inclua segredos); nunca logue tokens ou dados sensíveis no console; mapeie erros `ProblemDetails` para mensagens amigáveis via i18n.

## Comandos

```powershell
pnpm --filter app dev        # Expo dev server (w = web)
pnpm --filter app lint
pnpm --filter app typecheck
pnpm --filter app test
pnpm --filter app build      # export web para a Vercel (dist/)
```
