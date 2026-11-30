## Context

Motivação e escopo: ver `proposal.md`. Requisitos observáveis: ver `specs/identity/*/spec.md`.

Estado atual relevante (observado no código da branch `feat/auth`, criada a partir de `feat/postgres-and-queryn-mcp`):

- `Nosu.Api/Extensions/SecurityExtensions.cs` já registra `AddJwtBearer` (HS256 com `Jwt:SigningKey`, `MapInboundClaims = false`), **fallback policy** exigindo usuário autenticado e as políticas de rate limiting `auth` (10/min por IP) e `write`. Porém, se a chave estiver ausente, o JwtBearer fica sem `TokenValidationParameters` — não há validação na inicialização.
- `HttpCurrentUser` já lê `sub`/`email`; `AuditableEntityInterceptor` já preenche `CreatedAt/By` e `UpdatedAt/By` via `TimeProvider` + `ICurrentUser`, mas nenhum `DbContext` o utiliza ainda.
- `ModuleDbContextBase` aplica schema por módulo, `outbox_messages` e filtros globais de `IHouseholdScoped`/`ISoftDeletable`. `UseNosuNpgsql` aplica snake_case e histórico de migrations por schema. Conexão Neon resolvida por `PostgresConnectionStringResolver` + variável `POSTGRE_CONNSTRING_PASS`.
- `CorrelationIdMiddleware` abre escopo de log com `CorrelationId`; Serilog usa `Enrich.FromLogContext()`; `LoggingPipelineBehavior` registra apenas o **nome** da request (não o conteúdo).
- `ValidationPipelineBehavior` converte falhas do FluentValidation em `ValidationError` usando `ErrorCode` → `ApiResults` gera ProblemDetails com `errors` agrupados por código.
- `Nosu.IntegrationTests` usa um `TestScheme` que substitui o JWT, sem banco. `Nosu.ArchitectureTests` valida camadas de módulos carregados no `AppDomain`.
- O **ADR-0006** define o uso de **ASP.NET Core Identity** + **JWT** (15 min) + **refresh token** opaco rotativo.

Restrições: AGENTS.md (Clean Architecture por módulo, `Result` em vez de exceções, `TimeProvider`, UUID v7, snake_case, sem `Database.Migrate()` no startup, sem Docker, testes no Neon, Cloud Run escalando a zero, sem segredos versionados, sem dados sensíveis em log).

## Goals / Non-Goals

**Goals:**

- Módulo `Identity` completo e isolado, cumprindo o ADR-0006 com **ASP.NET Core Identity (`AddIdentityCore`)** na camada `Infrastructure` sem contaminar o `Domain` nem criar tabelas `AspNet*`.
- Primitivas de segurança reutilizáveis por todos os módulos: `ICurrentUser` com `SessionId`, `RequirePermission(...)` e validação de sessão ativa a cada requisição (logout corta o acesso na hora).
- Modelo de dados em `snake_case` no schema `identity` que suporte, sem migration destrutiva futura: papéis por residência, novos papéis/permissões, menus dinâmicos, confirmação/recuperação por e-mail, login Google OAuth e exclusão LGPD (soft delete + anonimização).
- Cada regra coberta por teste unitário e cada endpoint (incluindo o script SQL do primeiro administrador) por teste de integração contra o **Neon Postgres**.

**Non-Goals:**

- Telas, armazenamento de token no cliente e renovação silenciosa (Fase 1.2).
- Envio de e-mail (confirmação, recuperação de senha) e qualquer integração com Resend.
- Endpoints de administração de usuários/papéis/menus e listagem/encerramento de sessões pelo usuário (o schema já suporta; o primeiro admin entra via query SQL).
- Chave assimétrica (RS256/ES256) e rotação de chave de assinatura com `kid`; pepper de senha.
- Purga automática de sessões expiradas e eventos antigos (job `/internal/...` em change futura).

## Decisions

### D1. Onde entra o ASP.NET Core Identity (`AddIdentityCore<User>` sem `IdentityDbContext`)

Usamos **`Microsoft.Extensions.Identity.Core` (`AddIdentityCore<User>`)** confinado na camada **`Nosu.Modules.Identity.Infrastructure`**, mantendo `User` como agregado puro de domínio (`AggregateRoot<UserId>`) e usando nosso próprio `IdentityDbContext` em vez de `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.

- **Onde o ASP.NET Core Identity atua (`Infrastructure`):**
  1. **`UserManager<User>` + `IdentityOptions`**: coordena criação de credenciais, normalização (`ILookupNormalizer`), rotação de `SecurityStamp` (`security_stamp`) e **lockout** (`MaxFailedAccessAttempts = 5`, `DefaultLockoutTimeSpan = 15 min`), consumindo nativamente o `TimeProvider` registrado no DI do .NET 10.
  2. **`Argon2idPasswordHasher : IPasswordHasher<User>`**: substitui o PBKDF2 padrão do Identity por Argon2id e usa `PasswordVerificationResult.SuccessRehashNeeded` nativo do Identity para atualizar hashes antigos no login.
  3. **`NosuPasswordValidator : IPasswordValidator<User>`**: pluga a política de senha forte e a lista de senhas comuns no pipeline do Identity.
  4. **`NosuUserStore`** (`IUserStore<User>`, `IUserPasswordStore<User>`, `IUserEmailStore<User>`, `IUserLockoutStore<User>`, `IUserSecurityStampStore<User>`): persiste a entidade `User` diretamente na tabela `identity.users` (`snake_case`, `UUID v7`). Em `IncrementAccessFailedCountAsync`, aplica a janela móvel de 15 minutos exigida por RN-AUTH-03 antes de incrementar o contador.
  5. **Preparação para fases futuras do ADR-0006:** deixa prontos `DataProtectorTokenProvider` + `SecurityStamp` para confirmação de e-mail (AUTH-02) e redefinição de senha (AUTH-06/07), e `IUserLoginStore<User>` (futura tabela `identity.user_external_logins`) para login com Google (AUTH-11).
- **O que fica fora do Identity padrão (próprio do Nōsu):**
  - `Domain` continua **100% livre de referências** a `Microsoft.AspNetCore.*` ou `Microsoft.Extensions.Identity.*` (verificado por `Nosu.ArchitectureTests`), e a `Application` recebe `Result<T>` por meio de portas próprias sem vazar `IdentityResult`.
  - Sessões rastreáveis e revogáveis imediatamente (`user_sessions`, `refresh_tokens`), RBAC com escopo (`Platform` | `Household`), árvore de `menu_items` e auditoria `security_events`.
- **Alternativas descartadas:**
  - Usar `IdentityDbContext<IdentityUser<Guid>>` (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`): forçaria herança de framework no Domain e tabelas `AspNetUsers`/`AspNetRoles`/`AspNetUserClaims` fora do padrão `snake_case`, sem suporte a escopo de papel nem menus.
  - Descartar totalmente o ASP.NET Core Identity: reabriria desnecessariamente o ADR-0006 e perderia `IPasswordHasher<T>`, `SecurityStamp`, lockout com `TimeProvider` e os provedores de token/login externo das próximas fases.
- **Consequência documental:** o **ADR-0006 permanece Aceito**; criaremos o **ADR-0010** apenas para **complementá-lo** detalhando o uso de `AddIdentityCore` com `IUserStore` customizado, a troca de PBKDF2 por Argon2id, a validação de sessão por requisição e o modelo RBAC/menus.

### D2. Argon2id com `Konscious.Security.Cryptography.Argon2` e formato PHC

- Parâmetros iniciais (baseline OWASP): **m = 19 456 KiB (19 MiB), t = 2, p = 1**, salt de **16 bytes** (`RandomNumberGenerator`), hash de **32 bytes**.
- Implementado em `Argon2idPasswordHasher` (implementando tanto `IPasswordHasher<User>` do ASP.NET Core Identity quanto `IPasswordHasher` da Application) e gravado em `password_hash` no formato PHC: `$argon2id$v=19$m=19456,t=2,p=1$<salt-b64>$<hash-b64>`.
- Na verificação, lê os parâmetros do próprio hash, compara com `CryptographicOperations.FixedTimeEquals` e retorna `SuccessRehashNeeded` quando os parâmetros atuais forem maiores (rehash transparente no login).
- Os bytes UTF-8 da senha são zerados (`CryptographicOperations.ZeroMemory`) após o uso.
- **Concorrência limitada:** um `SemaphoreSlim` (padrão 4, configurável em `Identity:PasswordHashing:MaxConcurrency`) limita hashes simultâneos por instância no Cloud Run.
- **Proteção contra enumeração por tempo e contra DoS por senha gigante:** quando o e-mail não existe **ou** quando o login/troca de senha recebe uma senha atual com mais de 128 caracteres, o sistema nunca passa a entrada longa ao Argon2id: executa a verificação contra um hash Argon2id "fantasma" pré-computado usando entrada fixa de 32 bytes (mantendo tempo constante e resposta `401` idêntica sem estourar memória/CPU). Na troca de senha, após validar `currentPassword`, a comparação `newPassword == currentPassword` usa `CryptographicOperations.FixedTimeEquals` em bytes UTF-8 sem recalcular um segundo Argon2id.
- Testes unitários usam parâmetros reduzidos via opções para manter a suíte rápida.

### D3. Política de senha (8–128 caracteres, espaços permitidos) + lista de senhas comuns

- `PasswordPolicy` (Domain, puro) avalia:
  - comprimento mínimo de **8** e máximo de **128** caracteres (alinhado ao OWASP ASVS / NIST SP 800-63B, evitando DoS por senhas gigantes no Argon2 e permitindo frases-senha);
  - **espaços simples (`' '`) permitidos** em qualquer posição e **proibição de `Trim()`** na senha (preserva exatamente o que o usuário digitou);
  - ao menos uma maiúscula, uma minúscula, um dígito e um caractere especial imprimível (`!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) && !char.IsControl(c)`);
  - ausência de caracteres de controle ou outros whitespaces como `\t`, `\r`, `\n` ou espaço não separável `\u00A0` (`Identity.Password.InvalidCharacters`);
  - retorno de **todas** as violações simultaneamente com códigos `Identity.Password.*`.
- `ICommonPasswordList` (Application) → implementação com recurso embutido (`common-passwords.txt`) em `FrozenSet<string>` case-insensitive (`Identity.Password.TooCommon`).
- As mesmas regras alimentam tanto o `PasswordRuleValidator` (FluentValidation na Application → ProblemDetails `400` com todos os códigos por campo) quanto o `NosuPasswordValidator : IPasswordValidator<User>` na Infrastructure (defesa em profundidade).

### D4. JWT HS256 com opções validadas na inicialização + OpenAPI Bearer

- `JwtOptions` (`Issuer`, `Audience`, `SigningKey`, `AccessTokenLifetime` = 15 min, `ClockSkew` = 30 s) em `Identity.Infrastructure`, registrado com `ValidateOnStart()`: `SigningKey` **obrigatória** com ≥ 32 bytes (256 bits) — a API não sobe sem ela (fail-closed).
- A configuração do `JwtBearerOptions` sai de `SecurityExtensions` e passa a ser feita por um `IConfigureNamedOptions<JwtBearerOptions>` do módulo, usando as mesmas opções que o emissor: `ValidAlgorithms = [HS256]`, `ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true`, `RequireExpirationTime = true`, `RequireSignedTokens = true`, `NameClaimType = "sub"`, `MapInboundClaims = false`. Em `JwtBearerEvents.OnChallenge` / `OnForbidden` (e no `OnRejected` do RateLimiter), suprimimos descrições internas de erro e delegamos ao `IProblemDetailsService` para garantir respostas `401`, `403` e `429` sempre em ProblemDetails (RFC 9457) com `traceId`.
- Emissão via `JsonWebTokenHandler` com claims mínimas `sub`, `email`, `jti` (UUID v7), `sid` (ID da `UserSession`), `iat`, `nbf`, `exp`; tempo vindo de `TimeProvider`.
- `OpenApiExtensions` registra o security scheme HTTP `Bearer` (`bearerFormat: "JWT"`) no documento `v1.json` para que o Scalar e o `@nosu/api-client` documentem autenticação nos endpoints protegidos.

### D5. Sessão como família de refresh tokens + corte imediato de acesso no logout

- `UserSession` é o agregado da sessão de um navegador/dispositivo: criado no login, guarda seus `RefreshToken`s, IP (`inet`), user agent (≤ 512), `expires_at` deslizante (30 dias a cada renovação) e `revoked_at`/`revoked_reason` (`Logout`, `PasswordChanged`, `RefreshTokenReuse`, `UserDisabled`).
- Refresh token: 32 bytes aleatórios em Base64Url no cookie; no banco apenas `SHA-256` (`bytea`, índice único).
- **Rotação atômica e distinção exata de reuso:**
  - Primeiro carrega token + sessão + usuário por `token_hash`. Se `token.UsedAt != null` → **reuso detectado** (revoga toda a sessão por `RefreshTokenReuse` e grava `RefreshTokenReuseDetected`). Se `session.RevokedAt != null` ou `token.ExpiresAt <= utcNow` → apenas `401 InvalidRefreshToken` sem falso alerta de roubo. Se `user.Status != Active` ou `user.DeletedAt != null` → revoga a sessão por `UserDisabled` e responde `401`.
  - Em seguida, dentro de transação, executa `UPDATE refresh_tokens SET used_at = @now, replaced_by_token_id = @newId WHERE id = @id AND used_at IS NULL AND revoked_at IS NULL` (`ExecuteUpdateAsync`): 1 linha afetada → insere o novo token e estende a sessão; 0 linhas afetadas (corrida concorrente que acabou de consumir o mesmo token) → trata como reuso, revoga a sessão e responde `401`.
- **Como o logout corta o acesso na hora (zero janela residual):**
  1. Em **toda** requisição autenticada, `JwtBearerEvents.OnTokenValidated` chama `IUserSessionValidator`, que executa uma consulta direta por PK (`user_sessions` ⨝ `users`, `AsNoTracking`, **sem cache entre requisições**) verificando `session.user_id == sub`, `revoked_at IS NULL`, `expires_at > utcNow`, `user.status == Active` e `user.deleted_at IS NULL`. Se falhar, `context.Fail(...)` responde `401` na hora.
  2. No `POST /api/v1/auth/logout`, o endpoint identifica a sessão tanto pelo cookie `nosu_rt` quanto pela claim `sid` de um `Authorization: Bearer` válido (caso o cliente envie apenas o Bearer ou ambos), grava `revoked_at = utcNow` na sessão e em seus refresh tokens e apaga o cookie. No milissegundo seguinte ao retorno `204`, qualquer tentativa de usar aquele access token bate em `revoked_at IS NOT NULL` no `OnTokenValidated` e recebe `401` imediatamente.

### D6. Cookie de refresh, rate limiting e concorrência no cadastro

- Cookie `nosu_rt`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`, `Expires` = expiração do refresh token. Removido (expirado) em logout e em qualquer falha de refresh.
- Rotas de identidade em `MapGroup("/api/v1/auth").WithTags("Auth")` — globais, **sem** `householdId`, pois conta de usuário antecede qualquer residência.
- **Rate limiting em todas as rotas de escrita de auth:** `register`, `login` e `refresh` usam `.AllowAnonymous().RequireRateLimiting("auth")` (10 req/min por IP); `logout` (anônimo) e `change-password` (autenticado) usam `.RequireRateLimiting("write")` (60 req/min), protegendo o banco contra flood sem impedir o logout legítimo caso o bucket `auth` tenha estourado no mesmo Wi-Fi residencial.
- **Corrida no cadastro + resolução preguiçosa do banco:** `register` valida unicidade previamente e também captura violação única `23505` em `uq_users_normalized_email` convertendo-a em `409 Conflict` (`Identity.User.EmailAlreadyInUse`), evitando `500` em requisições simultâneas. O registro do `IdentityDbContext` resolve a connection string de forma preguiçosa por escopo e inclui `IDesignTimeDbContextFactory<IdentityDbContext>` offline para que `dotnet ef migrations` e testes sem banco (`SystemEndpointsIntegrationTests`, exportação OpenAPI) funcionem mesmo sem `POSTGRE_CONNSTRING_PASS`.

### D7. RBAC consultado no servidor (fora do JWT) + primeiro admin via query SQL

- Tabelas `roles` (com `scope` `Platform` | `Household` e `is_system`), `permissions`, `role_permissions`, `user_roles` e `menu_items`. Papéis `Household` já ficam catalogados no schema `identity` para que o futuro módulo `Households` consulte suas permissões via `Contracts` (`IPermissionCatalog`).
- **Por que permissões e papéis ficam fora do JWT e são lidos no servidor:**
  - Se gravássemos `"roles": ["User"]` dentro do JWT, qualquer alteração de papel no banco (como promover o primeiro administrador ou remover o acesso de alguém) demoraria até 15 minutos para surtir efeito, até o token expirar.
  - Mantendo o JWT enxuto (apenas `sub` e `sid`), o `IPermissionProvider` consulta no banco (`AsNoTracking`, memorizado apenas durante a mesma requisição HTTP) os papéis e permissões atuais daquele `UserId`. Resultado: mudou o papel no banco → **já vale na próxima requisição**, sem relogar.
- **Autorização em endpoints:** `PermissionRequirement`, `PermissionAuthorizationHandler` e `.RequirePermission(params string[] codes)` em `BuildingBlocks.Presentation/Authorization`, com fallback fail-closed (`DenyAllPermissionProvider`) substituído pelo módulo `Identity`.
- **Menus (`GET /api/v1/auth/me/menus`):** monta a árvore ordenada de itens ativos cujas permissões o usuário possui (ou públicos para autenticados), omitindo agrupadores vazios. `label_key` carrega chaves i18n (`menu.chores`).
- **Concessão do primeiro `SystemAdministrator` via query SQL:**
  - Script versionado `apps/api/scripts/sql/grant-system-administrator.sql` (bloco transacional PL/pgSQL `DO $$ ... $$`) onde o operador define o e-mail alvo.
  - O script normaliza o e-mail (`UPPER(TRIM(...))`), exige que o usuário exista, esteja `Active` e `deleted_at IS NULL` (lançando `RAISE EXCEPTION` sem efeitos colaterais caso contrário), gera `UUID v7` compatível com PostgreSQL 16+, insere em `identity.user_roles` com `ON CONFLICT ON CONSTRAINT uq_user_roles_user_id_role_id DO NOTHING` e, somente quando uma nova linha é inserida (`FOUND`), grava o evento `RoleAssigned` em `identity.security_events`.

### D8. Auditoria e rastreio

- `security_events` (append-only) gravado na mesma transação da operação (`UserRegistered`, `LoginSucceeded`, `LoginFailed`, `AccountLockedOut`, `SessionRefreshed`, `RefreshTokenReuseDetected`, `LoggedOut`, `PasswordChanged`, `SessionsRevoked`, `RoleAssigned`). Falhas de login persistem contador + evento antes de retornar o `Result` de falha; e-mail inexistente não armazena o texto do e-mail (LGPD / prevenção de vazamento de tentativa de senha digitada no campo de e-mail).
- `IClientContext` expõe IP real, user agent (≤ 512) e correlation id. `UseForwardedHeaders` resolve `X-Forwarded-For`/`X-Forwarded-Proto` atrás de Vercel/Cloud Run.
- `UserLogContextMiddleware` (após `UseAuthentication`) injeta `UserId` e `SessionId` no `LogContext` do Serilog e `enduser.id` na `Activity` OpenTelemetry.
- `ICurrentUser` recebe `SessionId`; `IdentityDbContext` registra `AuditableEntityInterceptor` para preencher `created_by`/`updated_by`.
- Todos os comandos com senha/token sobrescrevem `PrintMembers`/`ToString` para redigir segredos.

### D9. Estrutura do módulo

```
src/Modules/Identity/
  Nosu.Modules.Identity.Domain/         Users/ (User, Email, DisplayName, UserStatus, PasswordPolicy, UserErrors)
                                        Sessions/ (UserSession, UserSessionId, RefreshToken, SessionRevocationReason)
                                        Authorization/ (Role, RoleScope, Permission, MenuItem, MenuPlacement)
                                        SecurityEvents/ (SecurityEvent, SecurityEventType)
  Nosu.Modules.Identity.Application/    Abstractions/ (IIdentityUserService, IPasswordHasher, ICommonPasswordList,
                                          IAccessTokenIssuer, IRefreshTokenGenerator, IClientContext,
                                          IUserRepository, IUserSessionRepository, IRefreshTokenConsumer, readers)
                                        Auth/Register|Login|Refresh|Logout|ChangePassword/ (Command + Handler + Validator)
                                        Me/GetCurrentUser|GetCurrentUserMenus/ (Query + Handler)
  Nosu.Modules.Identity.Infrastructure/ IdentityCore/ (NosuUserStore, Argon2idPasswordHasher, NosuPasswordValidator, IdentityUserService)
                                        Persistence/ (IdentityDbContext, Configurations/, Migrations/, Seed/)
                                        Security/ (JwtAccessTokenIssuer, JwtOptions, ConfigureJwtBearerOptions,
                                          UserSessionValidator, PermissionProvider, RefreshTokenGenerator)
                                        DependencyInjection.cs (AddIdentityModule)
  Nosu.Modules.Identity.Presentation/   AuthEndpoints.cs, Contracts/, RefreshTokenCookie.cs
  Nosu.Modules.Identity.Contracts/      IPermissionCatalog (para Households no futuro)
apps/api/scripts/sql/
  grant-system-administrator.sql
tests/Nosu.Modules.Identity.UnitTests/
tests/Nosu.IntegrationTests/Identity/
```

### D10. Modelo de dados (schema `identity`)

```mermaid
erDiagram
    users ||--o{ user_roles : "possui"
    roles ||--o{ user_roles : "atribuído em"
    roles ||--o{ role_permissions : "concede"
    permissions ||--o{ role_permissions : "incluída em"
    permissions |o--o{ menu_items : "exigida por"
    menu_items |o--o{ menu_items : "pai de"
    users ||--o{ user_sessions : "abre"
    user_sessions ||--o{ refresh_tokens : "família"
    users |o..o{ security_events : "sujeito (sem FK)"

    users {
        uuid id PK
        varchar254 email
        varchar254 normalized_email "uq parcial WHERE deleted_at IS NULL"
        varchar100 display_name
        varchar255 password_hash "PHC Argon2id"
        varchar100 security_stamp "ASP.NET Core Identity"
        timestamptz password_changed_at
        timestamptz email_confirmed_at "null"
        varchar50 status "Active | Disabled"
        int access_failed_count "ck >= 0"
        timestamptz last_access_failed_at "null"
        timestamptz lockout_end_at "null"
        timestamptz last_login_at "null"
        timestamptz created_at
        uuid created_by "null"
        timestamptz updated_at "null"
        uuid updated_by "null"
        timestamptz deleted_at "null"
    }
    roles {
        uuid id PK
        varchar100 code "uq"
        varchar50 scope "Platform | Household"
        varchar500 description
        boolean is_system
        timestamptz created_at
    }
    permissions {
        uuid id PK
        varchar150 code "uq"
        varchar50 module
        varchar500 description
        timestamptz created_at
    }
    role_permissions {
        uuid id PK
        uuid role_id FK
        uuid permission_id FK
        timestamptz created_at
    }
    user_roles {
        uuid id PK
        uuid user_id FK
        uuid role_id FK
        timestamptz created_at "atribuído em"
        uuid created_by "atribuído por"
    }
    menu_items {
        uuid id PK
        uuid parent_id FK "null"
        varchar100 code "uq"
        varchar150 label_key "chave i18n"
        varchar200 route "null"
        varchar50 icon "null"
        varchar50 placement "BottomNavigation | Overflow | Settings"
        int sort_order
        uuid required_permission_id FK "null"
        boolean is_active
    }
    user_sessions {
        uuid id PK
        uuid user_id FK
        inet ip_address "null"
        varchar512 user_agent "null"
        timestamptz created_at
        timestamptz last_refreshed_at "null"
        timestamptz expires_at
        timestamptz revoked_at "null"
        varchar50 revoked_reason "null"
    }
    refresh_tokens {
        uuid id PK
        uuid session_id FK
        bytea token_hash "uq, SHA-256"
        timestamptz created_at
        timestamptz expires_at
        timestamptz used_at "null"
        uuid replaced_by_token_id "null"
        timestamptz revoked_at "null"
    }
    security_events {
        uuid id PK
        varchar50 event_type
        uuid user_id "null, sem FK"
        uuid session_id "null, sem FK"
        inet ip_address "null"
        varchar512 user_agent "null"
        varchar128 correlation_id "null"
        jsonb metadata "null"
        timestamptz occurred_at
    }
```

Detalhes:

- **Sem `household_id`**: identidade é dado de plataforma, não de residência (documentado no módulo).
- PK `id uuid` (UUID v7) inclusive nas tabelas de junção, com `uq_role_permissions_role_id_permission_id` e `uq_user_roles_user_id_role_id`.
- Índices: `uq_users_normalized_email` (parcial `deleted_at IS NULL`), `uq_roles_code`, `uq_permissions_code`, `uq_menu_items_code`, `uq_refresh_tokens_token_hash`, `ix_refresh_tokens_session_id`, `ix_user_sessions_user_id` (parcial `revoked_at IS NULL`), `ix_user_roles_role_id`, `ix_role_permissions_permission_id`, `ix_menu_items_parent_id`, `ix_security_events_user_id_occurred_at`, `ix_security_events_event_type_occurred_at`.
- Checks: `ck_users_status`, `ck_users_access_failed_count_non_negative`, `ck_roles_scope`, `ck_menu_items_placement`, `ck_user_sessions_revoked_reason`, `ck_security_events_event_type` (incluindo `RoleAssigned`).
- Concorrência `xmin` em `users` e `user_sessions`. Soft delete apenas em `users` (LGPD futura). `security_events.user_id` sem FK para sobreviver à anonimização/exclusão.
- Enums persistidos como string (`HasConversion<string>()`), `inet` via `System.Net.IPAddress`, `jsonb` para `metadata`.
- **Seed** via `HasData` com GUIDs determinísticos fixos:

| Papel (scope)                    | Permissões                                                                                                                                                                                       |
| -------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `User` (Platform, sistema)       | `dashboard.access`, `households.access`, `chores.access`, `finance.access`, `calendar.access`, `shopping.access`, `issues.access`, `goals.access`, `reminders.access`, `identity.profile.manage` |
| `SystemAdministrator` (Platform) | todas as de `User` + `identity.users.read`, `identity.users.manage`, `identity.roles.manage`, `identity.security-events.read`                                                                    |

| Menu (`code`)           | `label_key`                  | `route`                  | `placement`      | Permissão                       |
| ----------------------- | ---------------------------- | ------------------------ | ---------------- | ------------------------------- |
| `home`                  | `menu.home`                  | `/`                      | BottomNavigation | `dashboard.access`              |
| `chores`                | `menu.chores`                | `/chores`                | BottomNavigation | `chores.access`                 |
| `shopping`              | `menu.shopping`              | `/shopping`              | BottomNavigation | `shopping.access`               |
| `calendar`              | `menu.calendar`              | `/calendar`              | BottomNavigation | `calendar.access`               |
| `finance`               | `menu.finance`               | `/finance`               | Overflow         | `finance.access`                |
| `goals`                 | `menu.goals`                 | `/goals`                 | Overflow         | `goals.access`                  |
| `issues`                | `menu.issues`                | `/issues`                | Overflow         | `issues.access`                 |
| `reminders`             | `menu.reminders`             | `/reminders`             | Overflow         | `reminders.access`              |
| `households`            | `menu.households`            | `/settings/households`   | Settings         | `households.access`             |
| `profile`               | `menu.profile`               | `/settings/profile`      | Settings         | `identity.profile.manage`       |
| `admin` (pai, sem rota) | `menu.admin`                 | —                        | Settings         | —                               |
| `admin.users`           | `menu.admin.users`           | `/admin/users`           | Settings         | `identity.users.read`           |
| `admin.security-events` | `menu.admin.security-events` | `/admin/security-events` | Settings         | `identity.security-events.read` |

### D11. Estratégia de testes (unitários + integração no Neon Postgres)

- **Unitários (`Nosu.Modules.Identity.UnitTests`)** com `FakeTimeProvider`, NSubstitute e Shouldly: `PasswordPolicy` (8–128 caracteres, espaços preservados sem `Trim`, caracteres de controle, cada regra e combinações), `Email` (normalização), `User` e `NosuUserStore` + `UserManager<User>` (lockout RN-AUTH-03 com janela de 15 min, reset no sucesso, rotação de `SecurityStamp`, escopo de papel), `UserSession` (rotação, reuso revoga família, expiração deslizante, revogação imediata idempotente), `Argon2idPasswordHasher` (PHC, salts distintos, `Success`/`SuccessRehashNeeded`/`Failed`, hash adulterado), `JwtAccessTokenIssuer`, lista de senhas comuns, validators, handlers e montagem da árvore de menus.
- **Integração no Neon (`Nosu.IntegrationTests/Identity`, trait `Category=Integration`)**:
  - Executa **diretamente no Neon Postgres** (sem Docker — ADR-0008), resolvendo `ConnectionStrings:Nosu` + `POSTGRE_CONNSTRING_PASS` (branch `dev` localmente e `preview/pr-<n>` no CI).
  - A `NeonIdentityDatabaseFixture` deriva a conexão direta do Neon (removendo o sufixo `-pooler` para DDL/migrations conforme boas práticas do Neon), varre bancos temporários órfãos antigos (`nosu_test_*`), cria um banco isolado `nosu_test_<id>`, aplica `IdentityDbContext.Database.MigrateAsync()` no schema real `identity` e remove o banco no `DisposeAsync`.
  - `IdentityApiFactory` sobe a API real com JWT HS256 e `FakeTimeProvider` compartilhado com o ASP.NET Core Identity e o JwtBearer.
  - Cobre todos os cenários das specs: cadastro 201 / 400 (8–128, espaços preservados, senha comum) / **409 para e-mail duplicado**; login 200 com cookie `nosu_rt` / 401 genérico; lockout e desbloqueio via `FakeTimeProvider`; **logout (com cookie e apenas com Bearer) cortando o acesso do JWT na hora (`401` imediato)**; refresh rotativo e reuso revogando a família; `alg: none`/adulterado/expirado → 401; `/auth/me` e `/auth/me/menus`; **execução real do script `grant-system-administrator.sql` no Neon** validando idempotência, erro em e-mail inexistente, evento `RoleAssigned` e aparição imediata do menu `admin` sem novo login; `RequirePermission` → 401/403/200; troca de senha revogando outras sessões e preenchendo `updated_by`; auditoria sem segredos e rate limit 429.
- **Arquitetura (`Nosu.ArchitectureTests`)**: carrega explicitamente todos os assemblies do `Identity` e garante que `Domain` não referencie `Microsoft.Extensions.Identity.*` nem EF Core, e que `Contracts` não dependa de camadas internas.

## Risks / Trade-offs

- **[Argon2 consome memória por hash; picos de login podem pressionar a instância do Cloud Run]** → semáforo de concorrência + limite máximo de 128 caracteres na senha + rate limiting `auth` + benchmark dos parâmetros (meta 100–300 ms).
- **[Query extra por requisição autenticada (validação de sessão na hora + permissões)]** → consultas por PK/índice com `AsNoTracking`, permissões lidas apenas uma vez por requisição quando exigidas; mesma região Neon/Cloud Run (`sa-east-1` / `southamerica-east1`). Garante corte imediato no logout e efeito imediato de mudanças de papel (RNF-09: P95 < 300 ms).
- **[Detecção de reuso pode deslogar usuário legítimo com várias abas renovando ao mesmo tempo]** → a Fase 1.2 implementará refresh "single-flight" com coordenação entre abas (`BroadcastChannel`/Web Locks); o servidor mantém a regra estrita de RN-AUTH-04.
- **[Conflito de concorrência (`xmin`) ao registrar falhas de login simultâneas]** → o login falho continua respondendo `401` genérico; o contador é best-effort sob corrida extrema, enquanto o rate limit por IP cobre o ataque.
- **[`409 Conflict` no cadastro informa que o e-mail já está em uso]** → decisão aceita para UX clara nesta fase sem confirmação por e-mail, mitigada pelo rate limiting `auth` (10 req/min por IP).
- **[X-Forwarded-For forjado pelo cliente]** → `ForwardLimit` ajustado ao número real de proxies (Vercel + Cloud Run) e validado no deploy de preview.
- **[Banco temporário de teste órfão no Neon se o processo de teste for interrompido à força]** → prefixo `nosu_test_` com timestamp + varredura automática de bancos órfãos antigos na abertura da fixture.

## Migration Plan

1. Merge de `feat/postgres-and-queryn-mcp` (dependência de conexão Neon) antes ou junto com `feat/auth`.
2. Criar o segredo `nosu-<env>-jwt-signing-key` (64 bytes aleatórios) no Secret Manager e mapeá-lo para `Jwt__SigningKey` no Cloud Run; localmente via `dotnet user-secrets`.
3. Gerar a migration `InitialIdentitySchema` (`dotnet ef migrations add ... --context IdentityDbContext`) e aplicá-la pelo pipeline com a connection string **direta** do Neon (nunca no startup). É apenas aditiva (novo schema `identity`), sem impacto em dados existentes.
4. Deploy da API. **Rollback:** reverter a revisão do Cloud Run; o schema `identity` é aditivo e não afeta revisões anteriores.
5. **Primeiro `SystemAdministrator`:** cadastrar a conta normalmente no app/API e executar `apps/api/scripts/sql/grant-system-administrator.sql` diretamente no branch do Neon informando o e-mail cadastrado — o acesso administrativo passa a valer na requisição seguinte, sem novo login.

## Open Questions

- Número exato de proxies na cadeia Vercel → Cloud Run para fixar `ForwardLimit` (validar no primeiro deploy de preview; não altera specs).
- Lista final de senhas comuns (tamanho e origem) — iniciar com lista curada embutida; pode crescer sem mudar o contrato.
- Retenção de `security_events` e sessões expiradas (proposta: 180 dias / 30 dias após expiração), a implementar com o job de limpeza `/internal/...`.
