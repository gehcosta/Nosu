# Changelog

Todas as mudanças relevantes do projeto **Nōsu** são documentadas neste arquivo.

O formato segue [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/) e o versionamento segue [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [Unreleased]

### Adicionado

- **Módulo `Identity` — Fase 1.1 (back-end de autenticação, RBAC e auditoria em `feat/auth`):**
  - Estrutura Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Presentation`, `Contracts`) no monólito modular `.NET 10` (`AUTH-01`, `AUTH-03`, `AUTH-04`, `AUTH-05`, `AUTH-09`, `AUTH-12`).
  - Integração com **ASP.NET Core Identity (`AddIdentityCore<User>`)** confinado na `Infrastructure` com `NosuUserStore` customizado (sem tabelas `AspNet*`) e **`IPasswordHasher<User>` com Argon2id** (formato PHC, salt aleatório de 16 bytes por usuário, `m=19456, t=2, p=1` — ~180 ms/hash, comparação em tempo constante, limpeza de memória, semáforo de concorrência, proteção contra DoS/enumeração por hash fantasma e rehash transparente).
  - Política de senha forte (`RN-AUTH-02`): 8 a 128 caracteres, espaços simples permitidos sem `trim` (suporte a frases-senha), maiúscula, minúscula, dígito, caractere especial e bloqueio de senhas comuns; unicidade de e-mail case-insensitive com `409 Conflict` (`RN-AUTH-01`).
  - Autenticação com **JWT HS256** de 15 minutos (claims mínimas `sub`, `email`, `jti`, `sid`, opções validadas na inicialização) + **refresh token opaco rotativo** de 30 dias em cookie `nosu_rt` (`httpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`) com detecção de reuso que revoga toda a sessão (`RN-AUTH-04`).
  - **Corte imediato no logout e na revogação:** validação de sessão ativa (`user_sessions` ⨝ `users`) no `OnTokenValidated` em toda requisição autenticada; `POST /api/v1/auth/logout` revoga a sessão tanto pelo cookie quanto pelo `sid` do Bearer token; `POST /api/v1/auth/change-password` revoga imediatamente as demais sessões.
  - Bloqueio temporário por 15 minutos após 5 falhas em janela móvel de 15 minutos via `TimeProvider` (`RN-AUTH-03`).
  - **RBAC amplo e menus dinâmicos:** schema PostgreSQL `identity` (migration `InitialIdentitySchema` com 9 tabelas + `outbox_messages` e seed inicial de `User`, `SystemAdministrator`, permissões e `menu_items`), `.RequirePermission(...)` avaliado no servidor fora do JWT, endpoints `GET /api/v1/auth/me` e `GET /api/v1/auth/me/menus`, e script SQL idempotente `apps/api/scripts/sql/grant-system-administrator.sql` para promoção do primeiro administrador.
  - **Auditoria e rastreabilidade:** trilha append-only `identity.security_events` (sem segredos), `UserLogContextMiddleware` enriquecendo Serilog (`UserId`, `SessionId`) e OpenTelemetry (`enduser.id`), preenchimento de `created_by`/`updated_by` via `AuditableEntityInterceptor`, `UseForwardedHeaders` e rate limiting em todas as rotas de escrita de autenticação (`auth` e `write`) com `ProblemDetails` RFC 9457.
  - Contrato OpenAPI exportado em `apps/api/openapi/v1.json` (com esquema `Bearer JWT`) e tipos TypeScript regenerados em `@nosu/api-client`.
  - Suíte completa com 81 testes automatizados (53 unitários do `Identity`, 12 de arquitetura com NetArchTest e 16 de integração incluindo 8 testes E2E rodando ao vivo no Neon Postgres).
- **Documentação e Knowledge Base:**
  - Adicionado [ADR-0010](docs/architecture/adr/0010-identity-core-argon2id-e-rbac.md) complementando o ADR-0006.
  - Especificação OpenSpec completa em `openspec/changes/add-identity-auth-backend/`.
  - Atualizados glossário, módulo `01-identidade-e-acesso.md`, perfis e permissões, roadmap, `security.md`, `backend.md`, `data.md`, `local-setup.md` e `AGENTS.md`.
- **Fundação (Fase 0):**
  - Monorepo `pnpm` + Turborepo + Lefthook + commitlint + Prettier (`feat/project-setup`).
  - Esqueleto do back-end `.NET 10` modular monolith com BuildingBlocks, observabilidade, OpenAPI e testes de arquitetura (`feat/api-skeleton`).
  - Esqueleto do front-end Expo Router + React Native Web + NativeWind + i18n `pt-BR` + `@nosu/api-client` (`feat/app-skeleton`).
  - Resolvedor de connection string Neon Postgres (`POSTGRE_CONNSTRING_PASS`), readiness probe `/health/ready`, servidor MCP `Nosu.Tools.Mcp` (`Queryn`) e plugin Context7 (`feat/postgres-and-queryn-mcp`).
