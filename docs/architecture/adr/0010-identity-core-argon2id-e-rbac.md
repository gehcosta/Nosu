# ADR-0010 — ASP.NET Core Identity Core sem `AspNet*`, Argon2id, revogação imediata e RBAC

- **Status:** Aceito
- **Data:** 2026-11-29
- **Decisores:** Equipe Nōsu

## Contexto

O [ADR-0006](0006-autenticacao-identity-jwt.md) definiu o uso de **ASP.NET Core Identity + JWT + refresh token rotativo** no módulo `Identity`. Ao detalhar a Fase 1.1 (back-end de autenticação), surgiram requisitos adicionais que precisavam ser harmonizados com o `AGENTS.md`:

- Hash de senhas com **Argon2id** e salt aleatório por usuário (substituindo o PBKDF2 padrão);
- Política de senha forte com **8 a 128 caracteres** e **espaços permitidos** (frases-senha sem `trim`), alinhada ao OWASP ASVS / NIST SP 800-63B;
- Tabelas limpas em `snake_case` no schema `identity` com **UUID v7**, sem poluir o banco com tabelas `AspNetUsers`/`AspNetRoles` nem vazar herança de framework (`IdentityUser`) para a camada `Domain` (Clean Architecture — ADR-0003);
- Logout e revogação de sessão cortando o acesso do JWT **imediatamente**, sem esperar a janela de 15 minutos do access token;
- Modelo RBAC amplo (`roles` com escopo `Platform` | `Household`, `permissions`, `role_permissions`, `user_roles` e árvore de `menu_items`) e auditoria imutável (`security_events`), com promoção do primeiro `SystemAdministrator` exclusivamente via script SQL versionado.

## Decisão

Complementar o ADR-0006 adotando os seguintes pontos no módulo `Identity`:

1. **ASP.NET Core Identity via `AddIdentityCore<User>` na `Infrastructure` (sem `IdentityDbContext`):**
   - `Domain` permanece 100% puro (`User : AggregateRoot<UserId>`, sem referência a pacotes do Identity ou EF Core).
   - `Infrastructure` registra `AddIdentityCore<User>()` (`Microsoft.Extensions.Identity.Core`) apoiado por um `NosuUserStore` customizado (`IUserStore`, `IUserPasswordStore`, `IUserEmailStore`, `IUserLockoutStore`, `IUserSecurityStampStore`) que persiste na tabela `identity.users` pelo `IdentityDbContext`.
   - `UserManager<User>` orquestra normalização de e-mail, `SecurityStamp` e lockout integrado ao `TimeProvider` nativo do `.NET 10` (com janela móvel de 15 minutos aplicada no store).
   - `IdentityResult` fica encapsulado na `Infrastructure`; a `Application` recebe sempre `Result` / `Result<T>`.
   - Os provedores de token do Identity (`DataProtectorTokenProvider`) e `IUserLoginStore<User>` ficam preparados para confirmação de e-mail (AUTH-02), recuperação de senha (AUTH-06/07) e Google OAuth (AUTH-11).
2. **Argon2id no `IPasswordHasher<User>`:**
   - Implementado com `Konscious.Security.Cryptography.Argon2` (100% gerenciado, sem binário nativo, mantendo portabilidade — RNF-14) no formato PHC (`$argon2id$v=19$m=19456,t=2,p=1$<salt-b64>$<hash-b64>`), salt de 16 bytes, hash de 32 bytes, comparação em tempo constante (`FixedTimeEquals`), limpeza de buffer (`ZeroMemory`), limite de concorrência por semáforo e hash fantasma para tempo constante e proteção contra DoS em entradas acima de 128 caracteres.
   - Rehash transparente no login via `PasswordVerificationResult.SuccessRehashNeeded`.
3. **Revogação imediata de sessão por consulta no `OnTokenValidated`:**
   - Cada login cria uma `UserSession` (`sid` no JWT). Toda requisição autenticada valida `user_sessions` ⨝ `users` (`AsNoTracking`, sem cache entre requisições) confirmando sessão ativa e usuário ativo. Logout (via cookie `nosu_rt` e/ou `sid` do Bearer), troca de senha e detecção de reuso cortam o acesso imediatamente.
4. **RBAC avaliado no servidor (fora do JWT) + bootstrap administrativo via SQL:**
   - O JWT carrega apenas `sub`, `email`, `jti` e `sid`. Permissões são lidas do banco sob demanda (memorizadas apenas no escopo da requisição HTTP), garantindo efeito imediato em alterações de papéis.
   - O primeiro `SystemAdministrator` é promovido pelo script idempotente `apps/api/scripts/sql/grant-system-administrator.sql`, nunca por endpoint público.

## Alternativas consideradas

| Alternativa                                     | Prós                                     | Contras                                                                                   |
| ----------------------------------------------- | ---------------------------------------- | ----------------------------------------------------------------------------------------- |
| `IdentityDbContext<IdentityUser<Guid>>` padrão  | Zero código de store                     | Cria tabelas `AspNet*`, polui o `Domain`, dificulta `UUID v7`, `RoleScope` e `menu_items` |
| Descartar completamente o ASP.NET Core Identity | Menos adaptadores na `Infrastructure`    | Reabre o ADR-0006 e reimplementa `SecurityStamp`, lockout, token providers e logins OAuth |
| Permissões gravadas como claims dentro do JWT   | Uma query a menos em rotas com permissão | Alterações de papel ou revogações demoram até 15 min; JWT cresce com novos módulos        |

## Consequências

- **Positivas:** preserva o ADR-0006 e o ecossistema do `.NET 10` Identity sem abrir mão de Clean Architecture, `snake_case`, Argon2id, logout imediato e RBAC pronto para múltiplos módulos.
- **Negativas / riscos:** adiciona 1 consulta indexada por PK (`user_sessions`) por requisição autenticada e exige um `NosuUserStore` enxuto (~180 linhas) mantido na `Infrastructure`.
- **Ações decorrentes:** atualizar `security.md`, `backend.md`, `01-identidade-e-acesso.md` e registrar o benchmark do Argon2id abaixo após a implementação.

## Benchmark Argon2id

Medido em `.NET 10.0.15` (x64) com os parâmetros padrão de produção (`m = 19456 KiB`, `t = 2`, `p = 1`, salt de 16 bytes, hash de 32 bytes): **180,1 ms por hash** — dentro da faixa recomendada pelo OWASP (100–300 ms). Recomenda-se repetir a medição no ambiente Cloud Run após o primeiro deploy de preview para calibração fina se necessário.
