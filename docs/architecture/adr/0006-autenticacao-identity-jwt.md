# ADR-0006 — Autenticação própria com ASP.NET Core Identity + JWT

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

Precisamos de cadastro, login e recuperação de senha para web e, futuramente, apps nativos, mantendo portabilidade para VPS/AWS e custo zero por usuário.

## Decisão

Implementar autenticação no módulo `Identity` com **ASP.NET Core Identity** (gestão de usuários, hash, lockout, tokens) e emissão de **JWT** (access token de 15 min) + **refresh token** opaco, rotativo, com detecção de reuso. Na web, o refresh token trafega em cookie httpOnly first-party (via rewrite da Vercel); no nativo, em armazenamento seguro.

## Alternativas consideradas

| Alternativa               | Prós                | Contras                                |
| ------------------------- | ------------------- | -------------------------------------- |
| Firebase Auth             | Social login pronto | Lock-in Google, usuários fora do banco |
| Clerk / Auth0 / Neon Auth | Integração rápida   | Custo por MAU, lock-in                 |

## Consequências

- Controle total e dados no próprio banco.
- Responsabilidade de implementar com rigor os fluxos de segurança (ver `security.md`).
- Login social poderá ser adicionado depois (AUTH-11) via provedores externos do próprio ASP.NET Core.
