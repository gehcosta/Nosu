## Why

O Nōsu ainda não possui nenhum mecanismo real de autenticação: a API já exige usuário autenticado por política de fallback (`SecurityExtensions`), mas não existe módulo `Identity`, tabela de usuários, emissão de JWT nem sessão. Sem isso nenhum módulo de negócio (residências, tarefas, finanças…) pode ser entregue, e a auditoria (`created_by`/`updated_by`) fica sempre nula. Esta é a primeira feature do MVP (Fase 1) e a base de segurança de todo o sistema, por isso vem antes de qualquer outro módulo.

Esta change cobre a **Fase 1.1 — back-end**. O front-end (telas de login/cadastro, armazenamento do access token em memória, renovação silenciosa) será a **Fase 1.2**, em change separada, consumindo o contrato OpenAPI gerado aqui.

## What Changes

- **Novo módulo `Identity`** (`apps/api/src/Modules/Identity/Nosu.Modules.Identity.{Domain,Application,Infrastructure,Presentation,Contracts}`) com `IdentityDbContext` no schema PostgreSQL `identity` e migration inicial, integrando **ASP.NET Core Identity (`AddIdentityCore`)** na camada `Infrastructure` com `IUserStore` customizado sobre tabelas limpas em `snake_case` (honrando o ADR-0006 sem tabelas `AspNet*` e mantendo o `Domain` puro).
- **Cadastro de usuário** (AUTH-01) com e-mail único sem diferenciar maiúsculas/minúsculas retornando `409 Conflict` quando já cadastrado (RN-AUTH-01) e **política de senha forte**: **8 a 128 caracteres**, permitindo **espaços** (frases-senha, sem `trim`), exigindo ao menos uma letra maiúscula, uma minúscula, um número e um caractere especial, e fora de uma lista de senhas comuns (altera RN-AUTH-02).
- **Hash de senha com Argon2id** e salt aleatório por usuário plugado no `IPasswordHasher<User>` do ASP.NET Core Identity (formato PHC com parâmetros embutidos e rehash transparente via `SuccessRehashNeeded`). A senha **nunca** é persistida, logada ou retornada em texto plano.
- **Login com JWT** (AUTH-03): access token assinado (HS256, 15 min) com claims mínimas (`sub`, `email`, `jti`, `sid`), e **refresh token opaco rotativo** de 30 dias com detecção de reuso que revoga a sessão inteira (AUTH-04, RN-AUTH-04). Na web o refresh token trafega apenas em cookie `httpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`.
- **Sessões rastreáveis e corte imediato no logout** (`user_sessions`): cada login cria uma sessão com IP, user agent e datas; toda requisição autenticada consulta no banco se a sessão (`sid`) continua ativa (sem cache entre requisições). Assim, **logout** (AUTH-05 — identificando a sessão pelo cookie de refresh e/ou pelo `sid` do Bearer token) e **alteração de senha logado** (AUTH-09 — revogando as demais sessões) **cortam o acesso na hora**, invalidando o JWT imediatamente sem esperar os 15 minutos expirarem.
- **Bloqueio temporário** após 5 falhas em 15 min por 15 min (RN-AUTH-03) orquestrado via `UserManager<User>` + `TimeProvider`, com respostas genéricas que não revelam se o e-mail existe e verificação de hash "fantasma" contra enumeração por tempo.
- **RBAC amplo e avaliação em tempo real**: tabelas `roles` (com escopo `Platform` | `Household`), `permissions`, `role_permissions`, `user_roles` e `menu_items` (menus filtrados por permissão, rótulos como chaves i18n). Os papéis e permissões **não** ficam gravados dentro do JWT — o servidor os consulta no banco a cada requisição (`RequirePermission("...")`), para que conceder ou remover um papel valha imediatamente sem exigir novo login. Novo usuário recebe o papel `User`; o primeiro `SystemAdministrator` é promovido via **script SQL versionado e idempotente** (`apps/api/scripts/sql/grant-system-administrator.sql`).
- **Endpoints `GET /api/v1/auth/me`** (usuário, papéis e permissões) e **`GET /api/v1/auth/me/menus`** (árvore de menus permitida para montar a navegação mobile).
- **Auditoria e rastreio**: tabela append-only `security_events` (cadastro, login com sucesso/falha, bloqueio, refresh, reuso detectado, logout, troca de senha, revogação de sessões e concessão de papel via query); `UserId`/`SessionId` enriquecidos em todos os logs Serilog e no trace OpenTelemetry; `ICurrentUser` passa a alimentar de fato `created_by`/`updated_by` via `AuditableEntityInterceptor`.
- **Endurecimento do host**: opções JWT validadas na inicialização (fail-closed sem chave), algoritmo fixado, forwarded headers para obter o IP real atrás de Vercel/Cloud Run, rate limiting `auth` aplicado às rotas públicas de autenticação.
- **Documentação**: novo **ADR-0010** (complementando o ADR-0006 com `AddIdentityCore` sem `AspNet*`, Argon2id, sessões com revogação imediata e RBAC/menus), atualização de `security.md`, `backend.md`, módulo `01-identidade-e-acesso.md` (seção Detalhamento + RN-AUTH-02 revisada + novas regras) e glossário.
- **Testes e contrato**: suíte unitária completa + testes de integração rodando diretamente no **Neon Postgres** (banco temporário isolado por execução, sem Docker); `apps/api/openapi/v1.json` exportado e `@nosu/api-client` regenerado (somente tipos; sem telas).

**Fora de escopo (fases seguintes):** confirmação de e-mail (AUTH-02), esqueci/redefinir senha (AUTH-06/07), edição de perfil e foto (AUTH-08), exclusão/exportação LGPD (AUTH-10), login com Google (AUTH-11), gestão de sessões pelo usuário (listar/encerrar dispositivos), endpoints administrativos de papéis/permissões, papéis por residência aplicados na prática (dependem do módulo `Households`), refresh token no corpo para apps nativos, 2FA e telas do front-end (Fase 1.2).

## Capabilities

### New Capabilities

- `identity/user-account`: cadastro de usuário (409 para e-mail duplicado), política de senha forte (8–128 caracteres com espaços permitidos), hash Argon2id com salt e alteração de senha pelo usuário autenticado.
- `identity/session-authentication`: login com e-mail/senha, emissão e validação de JWT, refresh token rotativo com detecção de reuso, sessões rastreáveis, logout com corte imediato de acesso e bloqueio por tentativas falhas.
- `identity/access-control`: modelo RBAC (papéis, permissões, menus), concessão do primeiro administrador via query SQL, autorização de endpoints por sessão JWT e por permissão consultada no servidor, e endpoints `me` / `me/menus`.
- `identity/security-audit`: registro de eventos de segurança, correlação de logs/traces com o usuário autenticado e preenchimento da auditoria `created_by`/`updated_by`.

### Modified Capabilities

_Nenhuma — não há specs existentes em `openspec/specs/`._

## Impact

- **Código novo**: `apps/api/src/Modules/Identity/**`, `apps/api/scripts/sql/grant-system-administrator.sql`, `apps/api/tests/Nosu.Modules.Identity.UnitTests`, testes de integração de auth no Neon em `apps/api/tests/Nosu.IntegrationTests`.
- **Código alterado**: `Nosu.Api` (`Program.cs`, `SecurityExtensions`, registro do módulo, middleware de contexto de log, forwarded headers), `Nosu.BuildingBlocks.Application` (`ICurrentUser.SessionId`, `IPermissionProvider`), `Nosu.BuildingBlocks.Infrastructure` (`HttpCurrentUser`, `DenyAllPermissionProvider`), `Nosu.BuildingBlocks.Presentation` (`RequirePermission`), `Nosu.ArchitectureTests`, `Nosu.slnx`, `Directory.Packages.props`.
- **Dependências**: `Microsoft.Extensions.Identity.Core` (já parte do `Microsoft.AspNetCore.App` no .NET 10); pacotes NuGet `Konscious.Security.Cryptography.Argon2` (Argon2id gerenciado), `Microsoft.EntityFrameworkCore.Design` para migrations e `Microsoft.Extensions.TimeProvider.Testing` nos testes.
- **Banco (Neon Postgres)**: novo schema `identity` (9 tabelas + `outbox_messages`) com dados de referência semeados (papéis, permissões, menus). Migration aplicada pelo pipeline, nunca no startup.
- **Configuração/segredos**: `Jwt:SigningKey` (≥ 256 bits) obrigatório fora de testes — local via `dotnet user-secrets`, produção via Secret Manager `nosu-prod-jwt-signing-key`.
- **API pública**: novas rotas anônimas `POST /api/v1/auth/register|login|refresh|logout` e autenticadas `GET /api/v1/auth/me`, `GET /api/v1/auth/me/menus`, `POST /api/v1/auth/change-password`. Rotas de identidade são globais (não pertencem a uma residência), portanto ficam fora do escopo `/households/{householdId}` por definição.
- **Front-end**: apenas regeneração de tipos em `@nosu/api-client`; integração visual na Fase 1.2.
