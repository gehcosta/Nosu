# Arquitetura — Segurança

## Autenticação (ADR-0006 e ADR-0010)

- **ASP.NET Core Identity (`AddIdentityCore<User>`)** confinado na `Infrastructure` com `NosuUserStore` customizado em `identity.users` (`snake_case`, `UUID v7`, sem tabelas `AspNet*`): gestão de credenciais, normalização, `SecurityStamp`, lockout integrado ao `TimeProvider` e **`IPasswordHasher<User>` com Argon2id** (formato PHC, salt aleatório de 16 bytes, `m=19456, t=2, p=1`, rehash transparente via `SuccessRehashNeeded`).
- **JWT** assinado (HS256, access token de 15 min) com claims mínimas: `sub` (UserId), `email`, `jti`, `sid` (SessionId). Validação estrita na inicialização (`Jwt:SigningKey` ≥ 256 bits) e algoritmo fixo.
- **Validação de sessão por requisição (corte imediato no logout):** toda requisição autenticada valida `user_sessions` ⨝ `users` (`AsNoTracking`, sem cache entre requisições) no evento `OnTokenValidated`. Logout (identificando a sessão pelo cookie `nosu_rt` e/ou pela claim `sid` do Bearer), troca de senha, reuso de token ou desativação do usuário cortam o acesso na hora (`401`).
- **Refresh token** opaco (256 bits aleatórios), armazenado **apenas como hash SHA-256** no banco, validade de 30 dias, **rotação atômica a cada uso** e **detecção de reuso** (revoga a sessão inteira). No cliente web, a renovação usa _single-flight_ por aba e serialização via `navigator.locks` entre abas (sem trafegar tokens em `BroadcastChannel`), além de `queryClient.clear()` + sinal `SESSION_CLEARED` no logout.
- **Recuperação de senha (`AUTH-06`, `AUTH-07`)**: token opaco de 256 bits armazenado apenas como hash SHA-256 em `identity.password_reset_tokens`, validade de 1 hora (`RN-AUTH-05`), uso único com consumo atômico, resposta uniforme `202 Accepted` sem enumeração (`RN-AUTH-06`), revogação imediata de todas as sessões ativas ao redefinir (`RN-AUTH-07`) e envio resiliente via Resend (`Microsoft.Extensions.Http.Resilience`).
- A residência ativa e as permissões **não** vão no JWT: a residência é informada na rota e validada a cada requisição, e as permissões de plataforma são consultadas no servidor por requisição (mudanças de papel valem na próxima requisição sem novo login).

### Entrega dos tokens por plataforma

| Plataforma      | Access token            | Refresh token                                                                |
| --------------- | ----------------------- | ---------------------------------------------------------------------------- |
| Web (Vercel)    | Memória (estado do app) | Cookie `nosu_rt` (`httpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`)    |
| Nativo (futuro) | Memória                 | `expo-secure-store` (Keychain/Keystore), enviado no corpo de `/auth/refresh` |

Para que o cookie seja **first-party** no navegador (Safari/ITP bloqueia cookies de terceiros), a Vercel faz **rewrite** de `https://<app>/api/*` → Cloud Run. Assim, front e API compartilham a mesma origem; `UseForwardedHeaders` extrai o IP real do cliente para rate limiting e auditoria.

## Autorização

- Política padrão: **toda rota exige autenticação**, exceto as explicitamente públicas (`[AllowAnonymous]` / `.AllowAnonymous()`).
- Autorização RBAC de plataforma via `.RequirePermission("...")` avaliada no servidor por `IPermissionProvider` (fallback fail-closed `DenyAllPermissionProvider`).
- Concessão do primeiro `SystemAdministrator` exclusivamente via script SQL versionado e idempotente (`apps/api/scripts/sql/grant-system-administrator.sql`), nunca via endpoint público.
- Filtro de residência: valida que o `sub` é **membro ativo** do `householdId` da rota; caso contrário retorna **404** (não revela a existência da residência).
- Permissões por papel/configuração verificadas na Application (ver `product/02-perfis-e-permissoes.md`).

## Isolamento entre residências (ADR-0007)

Defesa em profundidade:

1. **Rota** escopada por `householdId` + filtro de associação.
2. **Application**: `IHouseholdContext` fornece o `HouseholdId` validado; handlers nunca o recebem do corpo da requisição.
3. **Infrastructure**: _global query filter_ por `HouseholdId` em todas as entidades de negócio.
4. **Testes**: suíte de integração garante que usuário da residência A recebe 404 ao acessar recursos da B.
5. **Futuro**: Row-Level Security no Postgres como camada adicional.

## Proteções gerais

| Ameaça                            | Mitigação                                                                                                                       |
| --------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- |
| Força bruta / credential stuffing | Rate limiting por IP e por e-mail em `/auth/*`; lockout (RN-AUTH-03)                                                            |
| Enumeração de contas              | Respostas genéricas em login/recuperação                                                                                        |
| CSRF                              | Cookie `SameSite=Strict` + cabeçalho obrigatório `X-Nosu-Client: web` e validação estrita de `Origin` em `/refresh` e `/logout` |
| XSS                               | React escapa por padrão; `Content-Security-Policy` e `X-Frame-Options: DENY` na Vercel/API; sem `dangerouslySetInnerHTML`       |
| Injeção SQL                       | EF Core / parâmetros; nunca concatenar SQL                                                                                      |
| IDOR                              | Escopo por residência + verificação de autoria em edição/exclusão                                                               |
| Vazamento de segredos             | Secret Manager (GCP), env da Vercel, `dotnet user-secrets` local; varredura de segredos no CI                                   |
| Dados sensíveis em log            | Serilog com destructuring seguro; nunca logar senha, token, link de recuperação ou corpo de auth                                |
| Cabeçalhos                        | HSTS, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`, CSP                  |

## LGPD

- Base legal e consentimento registrados no cadastro (termos e política de privacidade).
- Exportação dos dados do titular (JSON) e exclusão de conta com anonimização (RN-AUTH-08).
- Minimização: coletar apenas o necessário (nome, e-mail, foto opcional).
