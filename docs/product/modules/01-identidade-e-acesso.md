# 01 — Identidade e acesso (`AUTH`)

| Item            | Valor                                         |
| --------------- | --------------------------------------------- |
| Fase            | 1 (MVP)                                       |
| Módulo back-end | `Identity`                                    |
| Status          | Fase 1.2 Implementada (back-end + mobile web) |

## Objetivo

Permitir que pessoas criem conta, autentiquem-se com segurança, recuperem sua senha, tenham permissões e menus controlados por RBAC e rastreabilidade completa de acessos e auditoria, servindo de base para todos os demais módulos.

## Escopo

**Inclui (Fases 1.1 e 1.2 — back-end + mobile web):** cadastro com e-mail e senha forte, login com JWT, sessões rastreáveis com corte imediato no logout, renovação por refresh token rotativo com detecção de reuso, solicitação e redefinição de senha por link de uso único (`AUTH-06`, `AUTH-07`), alteração de senha logado (`AUTH-09`), bloqueio temporário por tentativas falhas, RBAC (papéis, permissões e menus), consulta do usuário autenticado (`/auth/me`) e de seus menus (`/auth/me/menus`), concessão do primeiro administrador via query SQL, registro de eventos de segurança/auditoria, telas mobile web (`360 px+`), sessão exclusivamente em memória com renovação _single-flight_ / `navigator.locks` e tela branca temporária de diagnóstico pós-login.
**Próximas entregas da Fase 1 / futuras:** confirmação de e-mail (`AUTH-02`), edição de perfil/foto (`AUTH-08`), exclusão e exportação de dados LGPD (`AUTH-10`), login social Google/Apple (`AUTH-11`), 2FA e SSO.

> **Nota sobre multi-tenancy:** as rotas de identidade (`/api/v1/auth/...`) são **globais de plataforma**, pois o usuário se cadastra e autentica antes de escolher ou ingressar em uma residência. Todos os demais módulos de negócio continuam obrigatoriamente escopados em `/api/v1/households/{householdId}/...` (ADR-0007).

## Entidades principais

`User`, `UserSession`, `RefreshToken`, `PasswordResetToken`, `Role`, `Permission`, `MenuItem`, `SecurityEvent` (e, nas próximas fases, `UserProfile`, `EmailConfirmationToken`, `UserExternalLogin`).

## Requisitos funcionais

| Código  | Requisito                                                                                          | Fase |
| ------- | -------------------------------------------------------------------------------------------------- | ---- |
| AUTH-01 | O visitante pode se cadastrar com nome, e-mail e senha forte.                                      | 1    |
| AUTH-02 | O sistema envia e-mail de confirmação; contas não confirmadas têm acesso limitado.                 | 1    |
| AUTH-03 | O usuário pode fazer login com e-mail e senha recebendo JWT + cookie httpOnly de refresh.          | 1    |
| AUTH-04 | A sessão é mantida por refresh token rotativo e renovada sem novo login enquanto válida.           | 1    |
| AUTH-05 | O usuário pode encerrar a sessão (logout), cortando imediatamente o acesso do JWT e refresh token. | 1    |
| AUTH-06 | O usuário pode solicitar redefinição de senha por e-mail.                                          | 1    |
| AUTH-07 | O usuário pode redefinir a senha por link de uso único e com validade.                             | 1    |
| AUTH-08 | O usuário pode visualizar e editar seu perfil (nome de exibição, foto).                            | 1    |
| AUTH-09 | O usuário pode alterar a senha estando logado, revogando imediatamente as demais sessões.          | 1    |
| AUTH-10 | O usuário pode excluir sua conta e solicitar exportação de dados (LGPD).                           | 2    |
| AUTH-11 | Login social com Google e Apple.                                                                   | 5    |
| AUTH-12 | O usuário autenticado pode consultar seu perfil de acesso, papéis, permissões e menus permitidos.  | 1    |

## Regras de negócio

- **RN-AUTH-01** — O e-mail é único no sistema entre contas não excluídas (comparação sem diferenciar maiúsculas/minúsculas e ignorando espaços nas extremidades); duplicidade no cadastro retorna `409 Conflict` (`Identity.User.EmailAlreadyInUse`).
- **RN-AUTH-02** — Senha forte entre **8 e 128 caracteres**, permitindo **espaços simples** (suporte a frases-senha, sem `trim`), contendo ao menos 1 letra maiúscula, 1 letra minúscula, 1 dígito numérico e 1 caractere especial imprimível, sem caracteres de controle/outros whitespaces e fora da lista de senhas comuns. Armazenada exclusivamente como hash **Argon2id** com salt aleatório por usuário (nunca em texto plano).
- **RN-AUTH-03** — Após 5 tentativas de login falhas em 15 minutos, a conta é temporariamente bloqueada por 15 minutos; respostas de login falho são sempre genéricas (`401 Identity.Auth.InvalidCredentials`) com tempo constante.
- **RN-AUTH-04** — Access token JWT expira em 15 minutos (claims mínimas: `sub`, `email`, `jti`, `sid`); refresh token opaco expira em 30 dias, **rotativo** (cada uso gera um novo e invalida o anterior). Reuso de token já utilizado revoga toda a sessão imediatamente.
- **RN-AUTH-05** — Links de confirmação e redefinição são de uso único; validade de 24 h (confirmação) e 1 h (redefinição).
- **RN-AUTH-06** — A resposta de "esqueci minha senha" é sempre a mesma, exista ou não o e-mail (evita enumeração de contas).
- **RN-AUTH-07** — Redefinir a senha revoga todas as sessões ativas; alterar a senha logado (AUTH-09) revoga imediatamente todas as demais sessões, preservando a sessão atual.
- **RN-AUTH-08** — A exclusão de conta anonimiza o autor em registros compartilhados (comentários, tarefas) em vez de apagá-los, preservando o histórico da residência.
- **RN-AUTH-09** — Toda requisição autenticada valida que a sessão (`sid`) continua ativa e não revogada e que o usuário está ativo, garantindo corte imediato após logout, troca de senha, reuso ou desativação.
- **RN-AUTH-10** — Papéis e permissões não vão dentro do JWT; são avaliados no servidor a cada requisição, garantindo efeito imediato quando concedidos ou revogados. Todo cadastro público recebe o papel `User`; `SystemAdministrator` só é concedido via script SQL versionado (`apps/api/scripts/sql/grant-system-administrator.sql`).
- **RN-AUTH-11** — Eventos críticos de segurança são persistidos em trilha imutável (`identity.security_events`) sem segredos, e `UserId`/`SessionId` enriquecem todos os logs estruturados, traces e campos `created_by`/`updated_by`.

## Questões em aberto

- Exigir confirmação de e-mail antes de criar/entrar em uma residência? (a decidir ao implementar `AUTH-02`)

## Detalhamento (Fases 1.1 e 1.2 — Back-end e Mobile Web)

### Endpoints

| Método e Rota                       | Acesso / Rate Limit                        | Respostas principais                                                                                        |
| ----------------------------------- | ------------------------------------------ | ----------------------------------------------------------------------------------------------------------- |
| `POST /api/v1/auth/register`        | Público · política `auth`                  | `201 Created` (sem tokens), `400` (validação/senha), `409`, `429`                                           |
| `POST /api/v1/auth/login`           | Público · política `auth`                  | `200 OK` (`accessToken` + cookie `nosu_rt`), `401` genérico, `429`                                          |
| `POST /api/v1/auth/refresh`         | Público · `auth` + CSRF (`X-Nosu-Client`)  | `200 OK` (novo JWT + rotação cookie `nosu_rt`), `401`, `403`, `429`                                         |
| `POST /api/v1/auth/logout`          | Público · `write` + CSRF (`X-Nosu-Client`) | `204 No Content` (idempotente; revoga cookie e/ou `sid` do Bearer), `403`                                   |
| `POST /api/v1/auth/forgot-password` | Público · política `auth`                  | `202 Accepted` uniforme (`RN-AUTH-06`), `400` (e-mail inválido), `429`                                      |
| `POST /api/v1/auth/reset-password`  | Público · política `auth`                  | `204 No Content` (revoga todas as sessões — `RN-AUTH-07`), `400` (`InvalidPasswordResetToken`/senha), `429` |
| `GET /api/v1/auth/me`               | Autenticado                                | `200 OK` (dados do usuário, papéis e permissões efetivas), `401`                                            |
| `GET /api/v1/auth/me/menus`         | Autenticado                                | `200 OK` (árvore de menus ativos permitidos com `labelKey`), `401`                                          |
| `POST /api/v1/auth/change-password` | Autenticado · política `write`             | `204 No Content`, `400` (`InvalidCurrentPassword`/`SameAsCurrent`), `401`                                   |

### Códigos de erro estáveis

- `Identity.User.EmailAlreadyInUse` (`409`)
- `Identity.User.InvalidEmail`, `Identity.User.InvalidDisplayName`, `Identity.User.InvalidCurrentPassword` (`400`)
- `Identity.Password.TooShort`, `Identity.Password.TooLong`, `Identity.Password.MissingUppercase`, `Identity.Password.MissingLowercase`, `Identity.Password.MissingDigit`, `Identity.Password.MissingSpecialCharacter`, `Identity.Password.InvalidCharacters`, `Identity.Password.TooCommon`, `Identity.Password.SameAsCurrent` (`400`)
- `Identity.Auth.InvalidCredentials`, `Identity.Auth.InvalidRefreshToken` (`401`)
- `Identity.Auth.InvalidPasswordResetToken` (`400`)
- `Identity.Auth.CsrfValidationFailed` (`403`)
- `Identity.Role.InvalidScope` (`400`)

### Fluxo Mobile Web e Tela Branca Temporária de Diagnóstico

- Telas públicas em `/(auth)`: cadastro (`sign-up`), login (`sign-in`), esqueci minha senha (`forgot-password`) e redefinir senha (`reset-password`, removendo `?token=` da URL após leitura em memória).
- No boot do app web, o cliente executa renovação silenciosa (`POST /api/v1/auth/refresh` com _single-flight_ e `navigator.locks`) e hidrata `GET /api/v1/auth/me` + `GET /api/v1/auth/me/menus` antes de liberar rotas protegidas.
- Enquanto o módulo `Households` não existir, usuários autenticados seguem diretamente para `(app)/index.tsx`, exibindo a tela branca temporária de diagnóstico da sessão (identidade, papéis/privilégios com destaque para `SystemAdministrator`, menus autorizados, expiração regressiva do access token, auditoria de ausência de tokens em armazenamento do navegador, log sanitizado de eventos e ações de refresh, revalidação, troca de senha e logout imediato).

### Bootstrap do primeiro administrador

Após cadastrar a primeira conta via `POST /api/v1/auth/register`, execute `apps/api/scripts/sql/grant-system-administrator.sql` diretamente no branch Neon informando o e-mail cadastrado. O script é idempotente, valida que a conta existe e está ativa, atribui `SystemAdministrator` e grava o evento `RoleAssigned`.
