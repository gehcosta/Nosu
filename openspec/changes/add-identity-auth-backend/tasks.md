## 1. Documentação e decisões (antes do código)

- [x] 1.1 Criar `docs/architecture/adr/0010-identity-core-argon2id-e-rbac.md` (skill `new-adr`) complementando o ADR-0006: `AddIdentityCore<User>` na Infrastructure com `IUserStore` customizado em `snake_case` (sem tabelas `AspNet*`), troca de PBKDF2 por Argon2id (formato PHC), sessões revogáveis na hora e modelo RBAC/menus; atualizar `adr/README.md`
- [x] 1.2 Atualizar `docs/product/modules/01-identidade-e-acesso.md`: revisar RN-AUTH-02 (8–128 caracteres, espaços permitidos sem `trim`, maiúscula, minúscula, dígito, especial, lista comum), adicionar regras de corte imediato no logout, RBAC fora do JWT, primeiro admin via query SQL e auditoria, preencher "Detalhamento" e registrar que rotas de identidade são globais
- [x] 1.3 Atualizar `docs/architecture/security.md` (`AddIdentityCore` + Argon2id, validação de sessão por requisição cortando acesso na hora, permissões fora do JWT, cookie `nosu_rt`, forwarded headers, script SQL do primeiro admin) e `docs/architecture/backend.md`
- [x] 1.4 Adicionar ao `docs/product/01-glossario.md` os termos Sessão (`UserSession`), Token de renovação (`RefreshToken`), Papel de plataforma (`Role`/`RoleScope`), Permissão (`Permission`), Item de menu (`MenuItem`) e Evento de segurança (`SecurityEvent`)
- [x] 1.5 Commit `docs(kb): refine identity requirements and add adr-0010 identity core argon2id`

## 2. Estrutura do módulo e dependências

- [x] 2.1 Confirmar no Context7 as APIs usadas nas versões do projeto (`AddIdentityCore` / `UserManager<T>` com `TimeProvider` no .NET 10, Mediator 3 em múltiplos assemblies, EF Core 10 `ExecuteUpdateAsync`/`HasData`/`inet`/`jsonb` com Npgsql 10, JwtBearer 10 `JsonWebTokenHandler`/events, FluentValidation 12, xUnit v3 `Assert.SkipWhen`/traits)
- [x] 2.2 Adicionar ao `Directory.Packages.props`: `Konscious.Security.Cryptography.Argon2`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.Extensions.TimeProvider.Testing` (versões estáveis verificadas)
- [x] 2.3 Criar projetos `Nosu.Modules.Identity.{Domain,Application,Infrastructure,Presentation,Contracts}` com as referências permitidas (skill `new-module`, com `FrameworkReference Include="Microsoft.AspNetCore.App"` na Infrastructure/Presentation para `AddIdentityCore` e Minimal APIs) e `tests/Nosu.Modules.Identity.UnitTests`; incluir todos no `Nosu.slnx`
- [x] 2.4 Criar manifesto local de ferramentas com `dotnet-ef` (alinhado ao EF Core 10) e documentar em `docs/engineering/local-setup.md`
- [x] 2.5 Atualizar `Nosu.ArchitectureTests` para carregar explicitamente os assemblies do Identity, garantir que `Domain` não referencie `Microsoft.Extensions.Identity.*` nem EF Core, e que `Contracts` não dependa de camadas internas; garantir `dotnet build` sem avisos

## 3. Domain

- [x] 3.1 Implementar value objects `Email` (validação, trim, normalização invariável) e `DisplayName` (1–100 após trim) com erros `Identity.User.*`
- [x] 3.2 Implementar `PasswordPolicy` avaliando 8–128 caracteres, espaços permitidos sem `Trim()`, proibição de caracteres de controle/whitespaces não-espaço e exigência de maiúscula, minúscula, dígito e especial, retornando todas as violações (`Identity.Password.*`)
- [x] 3.3 Implementar agregado `User` (`Register`, `SecurityStamp` + rotação, `RecordFailedLogin` com janela móvel de 15 min de RN-AUTH-03, `RecordSuccessfulLogin`, `IsLockedOut`, `ChangePasswordHash`, `Disable`, `AssignRole` validando `RoleScope.Platform`, `UpdatePasswordHash` para rehash) usando instantes UTC e `Result`
- [x] 3.4 Implementar `Role`, `RoleScope`, `Permission`, `MenuItem`, `MenuPlacement` e IDs tipados (`RoleId`, `PermissionId`, `MenuItemId`)
- [x] 3.5 Implementar agregado `UserSession` com `RefreshToken` (criação, rotação com `replaced_by`, expiração deslizante de 30 dias, `Revoke(reason)` imediato e idempotente revogando todos os tokens) e `SessionRevocationReason`
- [x] 3.6 Implementar `SecurityEvent`/`SecurityEventType` (incluindo `RoleAssigned`, append-only, sem campos de segredo) e códigos de erro do módulo (`Identity.Auth.*`, `Identity.User.*`, `Identity.Password.*`, `Identity.Role.InvalidScope`)
- [x] 3.7 Testes unitários do Domain: política de senha (8–128, espaços preservados sem corte, caracteres de controle, cada regra e combinações); normalização de e-mail; janela de lockout; rotação de `SecurityStamp`; escopo de papel; rotação, reuso, expiração e revogação de sessão (com `FakeTimeProvider`)

## 4. Application

- [x] 4.1 Definir abstrações: `IIdentityUserService`, `IPasswordHasher`, `ICommonPasswordList`, `IAccessTokenIssuer`, `IAccessTokenSessionResolver` (extrai `sid` de Bearer válido no logout), `IRefreshTokenGenerator`, `IClientContext`, `IUserRepository`, `IUserSessionRepository`, `IRefreshTokenConsumer`, leitores `ICurrentUserReader`/`IMenuReader` e `IUnitOfWork`
- [x] 4.2 Adicionar `SessionId` a `ICurrentUser` (BuildingBlocks) e `IPermissionProvider` em `BuildingBlocks.Application` com implementação padrão fail-closed `DenyAllPermissionProvider` na Infrastructure de building blocks
- [x] 4.3 Implementar `PasswordRuleValidator` (FluentValidation) combinando `PasswordPolicy` + `ICommonPasswordList` (sem `Trim` na senha), emitindo um erro por regra com `ErrorCode`
- [x] 4.4 Implementar `RegisterUserCommand` + validator + handler (unicidade normalizada + captura de violação única `23505` → `409 Conflict` `Identity.User.EmailAlreadyInUse`, criação via `IIdentityUserService` com Argon2id, papel `User`, evento `UserRegistered`); sobrescrever `PrintMembers` para ocultar a senha
- [x] 4.5 Implementar `LoginCommand` + validator + handler (curto-circuito seguro com hash fantasma para e-mail inexistente ou senha > 128 chars sem estourar Argon2id, lockout via Identity + `TimeProvider`, resposta genérica `401`, rehash quando `SuccessRehashNeeded`, criação de sessão + refresh token + access token, eventos `LoginSucceeded`/`LoginFailed`/`AccountLockedOut`, persistência da falha antes de retornar)
- [x] 4.6 Implementar `RefreshSessionCommand` + handler (bloqueio de usuário inativo/excluído revogando sessão, distinção entre sessão já encerrada e reuso real `used_at != null`, consumo atômico transacional, rotação, eventos `SessionRefreshed`/`RefreshTokenReuseDetected`)
- [x] 4.7 Implementar `LogoutCommand` + handler idempotente identificando e revogando imediatamente a sessão pelo cookie de refresh e/ou pelo `sid` do Bearer token, gravando evento `LoggedOut`
- [x] 4.8 Implementar `ChangePasswordCommand` + validator + handler (senha atual, nova ≠ atual, rotação de `SecurityStamp`, revoga demais sessões na hora, eventos `PasswordChanged`/`SessionsRevoked`)
- [x] 4.9 Implementar `GetCurrentUserQuery` (dados, papéis, permissões) e `GetCurrentUserMenusQuery` (árvore filtrada, ordenada, omitindo pais vazios e itens inativos)
- [x] 4.10 Testes unitários de validators e handlers com NSubstitute: sucesso/falha de cada caso de uso, logout via cookie e via `sid`, eventos gerados sem segredos, revogação de sessões, árvore de menus e `ToString` redigido

## 5. Infrastructure e script SQL de bootstrap

- [x] 5.1 Criar `IdentityDbContext` (schema `identity`, herdando `ModuleDbContextBase`, com `AuditableEntityInterceptor` e `IDesignTimeDbContextFactory` offline para `dotnet ef`) e `IEntityTypeConfiguration` de todas as tabelas conforme D10 (incluindo `security_stamp` em `users` e `RoleAssigned` em `ck_security_events_event_type`)
- [x] 5.2 Criar seed `HasData` com GUIDs fixos para papéis (`User`, `SystemAdministrator`), permissões, `role_permissions` e menus da tabela do design
- [x] 5.3 Gerar a migration `InitialIdentitySchema` e revisar o SQL gerado (`dotnet ef migrations script`) quanto a nomes, tipos, constraints e índices
- [x] 5.4 Integrar ASP.NET Core Identity (`AddIdentityCore<User>`): implementar `NosuUserStore` (`IUserStore`, `IUserPasswordStore`, `IUserEmailStore`, `IUserLockoutStore` com janela móvel de 15 min, `IUserSecurityStampStore`), `NosuPasswordValidator : IPasswordValidator<User>` e `IdentityUserService` mapeando para `Result<T>`
- [x] 5.5 Implementar `Argon2idPasswordHasher` (`IPasswordHasher<User>` + `IPasswordHasher`, PHC, salt 16 B, hash 32 B, m=19456/t=2/p=1 configuráveis, `FixedTimeEquals`, `ZeroMemory`, semáforo de concorrência, hash fantasma, `SuccessRehashNeeded`) e `CommonPasswordList` com recurso embutido `common-passwords.txt`
- [x] 5.6 Implementar repositórios, `RefreshTokenConsumer` (`ExecuteUpdateAsync` condicional), leitores `AsNoTracking` e `PermissionProvider` (consulta no banco por requisição, memorizada no escopo HTTP, sem gravar permissões no JWT)
- [x] 5.7 Implementar `JwtOptions` com `ValidateOnStart` (chave ≥ 32 bytes), `JwtAccessTokenIssuer`, `AccessTokenSessionResolver` e `RefreshTokenGenerator` (32 bytes, Base64Url, SHA-256)
- [x] 5.8 Implementar `ConfigureJwtBearerOptions` (HS256 fixo, validações estritas) e `UserSessionValidator` em `OnTokenValidated` consultando a sessão a cada requisição (sem cache) para cortar o acesso no instante do logout
- [x] 5.9 Implementar `HttpClientContext` (`IClientContext`), atualizar `HttpCurrentUser` com `SessionId` (`sid`) e expor `AddIdentityModule(IServiceCollection, IConfiguration)`
- [x] 5.10 Criar o script SQL versionado e idempotente `apps/api/scripts/sql/grant-system-administrator.sql` (exige conta existente, `Active` e não excluída, gera UUID v7 compatível com PG 16+, insere `SystemAdministrator` em `identity.user_roles` e registra `RoleAssigned` apenas na 1ª concessão) e documentar seu uso
- [x] 5.11 Testes unitários de Infrastructure: `NosuUserStore` + `UserManager<User>` com `FakeTimeProvider`; `Argon2idPasswordHasher` (PHC, salts distintos, `SuccessRehashNeeded`, adulteração); JWT claims/expiração/assinatura; lista de senhas comuns

## 6. Presentation e host

- [x] 6.1 Implementar `PermissionRequirement`, `PermissionAuthorizationHandler` e extensão `RequirePermission(params string[])` em `BuildingBlocks.Presentation/Authorization`
- [x] 6.2 Implementar `RefreshTokenCookie` (nome `nosu_rt`, `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`, expiração e remoção) e DTOs de request/response
- [x] 6.3 Implementar `AuthEndpoints` (`/api/v1/auth`: `register`, `login`, `refresh` com `.AllowAnonymous().RequireRateLimiting("auth")`; `logout` anônimo lendo cookie e/ou Bearer e `change-password` autenticado com `.RequireRateLimiting("write")`; `me` e `me/menus` autenticados) com `TypedResults` e metadados OpenAPI completos
- [x] 6.4 Atualizar `Program.cs`, `SecurityExtensions` e `OpenApiExtensions`: registrar `AddIdentityModule` (resolução preguiçosa da conexão), assemblies do módulo, handler de permissão, `UseForwardedHeaders`, `ProblemDetails` limpo em `401`/`403`/`429` (sem vazar detalhes internos de criptografia) e esquema `Bearer` JWT no OpenAPI/Scalar
- [x] 6.5 Implementar `UserLogContextMiddleware` (`UserId`/`SessionId` no `LogContext` e `enduser.id` na `Activity`) após `UseAuthentication`; garantir ausência de corpo de auth, `Authorization` ou `Cookie` nos logs
- [x] 6.6 Adicionar `Jwt:SigningKey` de exemplo ao `.env.example`, documentar `dotnet user-secrets set "Jwt:SigningKey"` no `local-setup.md` e confirmar que nenhum segredo está versionado

## 7. Testes de integração no Neon Postgres

- [x] 7.1 Criar `NeonIdentityDatabaseFixture` conectando ao Neon (`ConnectionStrings:Nosu` + `POSTGRE_CONNSTRING_PASS`, conexão direta sem `-pooler` para DDL/migrations), limpando bancos `nosu_test_*` órfãos, criando banco isolado `nosu_test_<id>`, aplicando `MigrateAsync()` do `IdentityDbContext` e removendo ao final; criar `IdentityApiFactory` (`BaseAddress = https://localhost` para tráfego do cookie `Secure`, JWT real e `FakeTimeProvider`, trait `Category=Integration`)
- [x] 7.2 Ajustar `NosuApiWebApplicationFactory` existente para fornecer `Jwt:SigningKey` de teste e manter os testes de tenancy verdes
- [x] 7.3 Testes de cadastro no Neon: `201` sem segredos, `400` com códigos de senha (7 chars, 129 chars, sem maiúscula/especial, controle, comum), senha com espaços preservada sem corte, **`409 Conflict` com e-mail já cadastrado em outra capitalização**, hashes distintos e papel `User`
- [x] 7.4 Testes de login no Neon: `200` com cookie `nosu_rt` e atributos corretos, refresh fora do corpo, `401` genérico para e-mail inexistente/senha errada, lockout e desbloqueio com `FakeTimeProvider`, sessões independentes
- [x] 7.5 Testes de token e corte imediato no Neon: claims mínimas, expirado/adulterado/`alg: none` → `401`, **access token usado imediatamente após logout retorna `401` na hora**, usuário desativado → `401`
- [x] 7.6 Testes de refresh no Neon: rotação válida, cookie ausente/expirado → `401` com remoção de cookie, reuso revoga toda a sessão (token novo e access token passam a falhar na hora)
- [x] 7.7 Testes de logout no Neon: `204` com cookie cortando refresh e access token na hora, **`204` enviando apenas `Authorization: Bearer` sem cookie revogando a sessão na hora**, idempotência em chamadas repetidas e preservação de outras sessões
- [x] 7.8 Testes de acesso e script do primeiro admin no Neon: `me` 401/200, `me/menus` para `User`, **execução real de `grant-system-administrator.sql` promovendo usuário cadastrado** (validando idempotência em 2ª execução, falha em e-mail inexistente, evento `RoleAssigned` e efeito imediato em `me/menus` e `RequirePermission` sem novo login)
- [x] 7.9 Testes de troca de senha no Neon: `204` e nova senha funcionando, `400` senha atual errada e nova igual à atual, demais sessões revogadas na hora e atual preservada, `updated_by` preenchido
- [x] 7.10 Testes de auditoria e proteção no Neon: eventos persistidos para cada tipo com IP/user agent/correlation id, `LoginFailed` sem e-mail e sem usuário para e-mail inexistente, nenhum segredo nos eventos; `429` ao exceder o rate limit

## 8. Contrato, qualidade e entrega

- [x] 8.1 Exportar `apps/api/openapi/v1.json` e regenerar `@nosu/api-client` (`pnpm --filter @nosu/api-client run generate`), sem editar `schema.gen.ts` à mão
- [x] 8.2 Rodar `dotnet build apps/api/Nosu.slnx`, `dotnet format apps/api/Nosu.slnx --verify-no-changes`, `dotnet test --solution apps/api/Nosu.slnx` (unitários + integração no Neon) e `pnpm -r run typecheck`
- [x] 8.3 Benchmark do Argon2id (meta 100–300 ms por hash) e registrar o resultado no ADR-0010
- [x] 8.4 Revisar o checklist de PR do AGENTS.md (sem segredos, sem dados sensíveis em log, snake_case, índices, migration aditiva) e a cobertura ≥ 80% em Domain/Application
- [x] 8.5 Commits semânticos atômicos em inglês e PR referenciando AUTH-01, AUTH-03, AUTH-04, AUTH-05, AUTH-09 e RN-AUTH-01..04
