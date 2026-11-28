# Arquitetura — Segurança

## Autenticação (ADR-0006)

- **ASP.NET Core Identity** para gestão de usuários: hash de senha (PBKDF2), lockout, tokens de confirmação/redefinição.
- **JWT** assinado (access token, 15 min) com claims mínimas: `sub` (UserId), `email`, `jti`.
- **Refresh token** opaco (256 bits aleatórios), armazenado **apenas como hash** no banco, validade de 30 dias, **rotação a cada uso** e **detecção de reuso** (revoga a família).
- A residência ativa **não** vai no JWT: é informada na rota e validada a cada requisição (permite trocar de residência sem novo token e revogar acesso imediatamente).

### Entrega dos tokens por plataforma

| Plataforma      | Access token            | Refresh token                                                                |
| --------------- | ----------------------- | ---------------------------------------------------------------------------- |
| Web (Vercel)    | Memória (estado do app) | Cookie `httpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`                |
| Nativo (futuro) | Memória                 | `expo-secure-store` (Keychain/Keystore), enviado no corpo de `/auth/refresh` |

Para que o cookie seja **first-party** no navegador (Safari/ITP bloqueia cookies de terceiros), a Vercel faz **rewrite** de `https://<app>/api/*` → Cloud Run. Assim, front e API compartilham a mesma origem.

## Autorização

- Política padrão: **toda rota exige autenticação**, exceto as explicitamente públicas (`[AllowAnonymous]` / `.AllowAnonymous()`).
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

| Ameaça                            | Mitigação                                                                                     |
| --------------------------------- | --------------------------------------------------------------------------------------------- |
| Força bruta / credential stuffing | Rate limiting por IP e por e-mail em `/auth/*`; lockout (RN-AUTH-03)                          |
| Enumeração de contas              | Respostas genéricas em login/recuperação                                                      |
| CSRF                              | Cookie `SameSite=Strict` restrito ao path de refresh; demais rotas usam Bearer                |
| XSS                               | React escapa por padrão; Content-Security-Policy na Vercel; sem `dangerouslySetInnerHTML`     |
| Injeção SQL                       | EF Core / parâmetros; nunca concatenar SQL                                                    |
| IDOR                              | Escopo por residência + verificação de autoria em edição/exclusão                             |
| Vazamento de segredos             | Secret Manager (GCP), env da Vercel, `dotnet user-secrets` local; varredura de segredos no CI |
| Dados sensíveis em log            | Serilog com destructuring seguro; nunca logar senha, token ou corpo de auth                   |
| Cabeçalhos                        | HSTS, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`                       |

## LGPD

- Base legal e consentimento registrados no cadastro (termos e política de privacidade).
- Exportação dos dados do titular (JSON) e exclusão de conta com anonimização (RN-AUTH-08).
- Minimização: coletar apenas o necessário (nome, e-mail, foto opcional).
