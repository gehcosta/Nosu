## Purpose

Controlar o que cada usuário autenticado pode acessar no Nōsu por meio de um modelo RBAC (papéis, permissões e menus) e garantir que todos os endpoints só aceitem requisições amparadas por uma sessão JWT válida.

## ADDED Requirements

### Requirement: Autenticação obrigatória por padrão

Todo endpoint da API MUST exigir um access token válido associado a uma sessão ativa, exceto os explicitamente públicos: `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout`, `/health`, `/health/ready`, `GET /api/v1/status` e a documentação OpenAPI em ambiente de desenvolvimento. Requisições sem token ou com token inválido MUST receber `401` em formato ProblemDetails. O comportamento existente de escopo por residência permanece: não-membro de uma residência recebe `404` (ADR-0007).

#### Scenario: Endpoint protegido sem token

- **WHEN** uma requisição a `GET /api/v1/auth/me` é feita sem cabeçalho `Authorization`
- **THEN** o sistema responde `401` em formato ProblemDetails

#### Scenario: Endpoint protegido com token válido

- **WHEN** uma requisição a `GET /api/v1/auth/me` é feita com `Authorization: Bearer <access token válido>` de sessão ativa
- **THEN** o sistema responde `200`

#### Scenario: Endpoint público sem token

- **WHEN** uma requisição a `POST /api/v1/auth/login` é feita sem token
- **THEN** o sistema processa a requisição normalmente

### Requirement: Modelo de papéis, permissões e menus

O sistema SHALL manter, no schema `identity`:

- um catálogo de **permissões** identificadas por código estável, único, em minúsculas e kebab-case, com segmentos separados por ponto e iniciado pelo módulo dono — `<modulo>.<acao>` ou `<modulo>.<recurso>.<acao>` (ex.: `chores.access`, `identity.users.read`);
- **papéis** identificados por código estável em PascalCase, cada um com um **escopo** `Platform` (vale para o usuário em todo o sistema) ou `Household` (definido aqui, atribuído por associação a uma residência em módulo futuro);
- a associação N:N entre papéis e permissões;
- a atribuição de papéis de escopo `Platform` a usuários, registrando quando e por quem foi feita;
- **itens de menu** hierárquicos (pai/filho), com código, chave de tradução (i18n), rota, ícone, posição de exibição, ordem, indicador de ativo e permissão opcional exigida para exibição.

Papéis de escopo `Household` MUST NOT ser atribuídos diretamente a usuários como papéis de plataforma. Papéis marcados como de sistema MUST NOT ser excluídos.

#### Scenario: Dados de referência iniciais

- **WHEN** a migration inicial do schema `identity` é aplicada
- **THEN** existem os papéis de plataforma `SystemAdministrator` e `User`, o catálogo inicial de permissões e o menu inicial do app

#### Scenario: Tentativa de atribuir papel de residência como papel de plataforma

- **WHEN** o domínio tenta atribuir a um usuário um papel de escopo `Household` como papel de plataforma
- **THEN** a operação falha com o código `Identity.Role.InvalidScope`

### Requirement: Papel padrão no cadastro

Todo usuário criado pelo cadastro público SHALL receber automaticamente o papel de plataforma `User`. O papel `SystemAdministrator` MUST NOT ser obtido por nenhum endpoint da API.

#### Scenario: Novo usuário recebe papel User

- **WHEN** um visitante conclui o cadastro
- **THEN** a conta criada possui o papel de plataforma `User` e nenhum outro

### Requirement: Concessão do primeiro administrador por query

O papel `SystemAdministrator` SHALL ser concedido exclusivamente por um script SQL versionado no repositório, executado manualmente por quem tem acesso direto ao banco, informando o e-mail de um usuário já cadastrado, ativo e não excluído. O script MUST ser idempotente (executá-lo novamente não duplica a atribuição nem grava novo evento), MUST falhar sem efeitos quando o e-mail não existir ou pertencer a conta inativa/excluída e MUST registrar um evento de segurança `RoleAssigned` na primeira concessão. A atribuição passa a valer na requisição seguinte do usuário, sem novo login.

#### Scenario: Promoção do primeiro administrador

- **WHEN** o operador executa o script com o e-mail de um usuário cadastrado e ativo
- **THEN** o usuário passa a ter os papéis `User` e `SystemAdministrator`
- **AND** um evento `RoleAssigned` é registrado
- **AND** sua próxima chamada a `GET /api/v1/auth/me/menus` inclui o menu de administração

#### Scenario: Script executado duas vezes

- **WHEN** o script é executado novamente para o mesmo e-mail
- **THEN** o usuário continua com uma única atribuição de `SystemAdministrator`
- **AND** nenhum evento `RoleAssigned` adicional é gravado

#### Scenario: E-mail inexistente ou conta inativa

- **WHEN** o script é executado com um e-mail não cadastrado ou de conta desativada/excluída
- **THEN** nenhuma atribuição nem evento é gravado e o script informa o erro

### Requirement: Autorização de endpoints por permissão

O sistema SHALL permitir que qualquer endpoint exija uma ou mais permissões. Os papéis e permissões do usuário MUST NOT ser gravados dentro do JWT: a cada requisição que exija permissão, o servidor SHALL consultar no banco os papéis de plataforma atribuídos naquele momento ao usuário da sessão (RN-PERM-02). Dessa forma, conceder ou remover um papel (inclusive a promoção a administrador via query SQL) passa a valer na requisição seguinte, sem exigir novo login nem renovação do token. Usuário autenticado sem a permissão exigida MUST receber `403` em ProblemDetails; usuário não autenticado MUST receber `401`.

#### Scenario: Usuário com a permissão exigida

- **WHEN** um usuário com papel que concede `identity.users.read` acessa um endpoint que exige essa permissão
- **THEN** o sistema processa a requisição

#### Scenario: Usuário sem a permissão exigida

- **WHEN** um usuário apenas com o papel `User` acessa um endpoint que exige `identity.users.read`
- **THEN** o sistema responde `403`

#### Scenario: Permissão concedida passa a valer sem novo login

- **WHEN** um papel com a permissão exigida é atribuído a um usuário já autenticado
- **THEN** a próxima requisição desse usuário com o mesmo access token é autorizada

### Requirement: Consulta do usuário autenticado

O sistema SHALL expor `GET /api/v1/auth/me`, retornando para o usuário da sessão: `id`, `email`, `displayName`, `isEmailConfirmed`, `createdAt`, a lista de códigos de papéis de plataforma e a lista de códigos de permissões efetivas. A resposta MUST NOT conter hash de senha, dados de sessão de outros dispositivos nem contadores de bloqueio.

#### Scenario: Dados do próprio usuário

- **WHEN** um usuário autenticado com papel `User` chama `GET /api/v1/auth/me`
- **THEN** o sistema responde `200` com seus dados, `roles` contendo `User` e `permissions` contendo as permissões desse papel

### Requirement: Menus permitidos ao usuário

O sistema SHALL expor `GET /api/v1/auth/me/menus`, retornando a árvore de itens de menu **ativos** que o usuário pode ver: itens sem permissão exigida ou cuja permissão o usuário possui. Os itens SHALL vir ordenados pela ordem definida e agrupados por pai; um item pai sem rota própria e sem filhos visíveis MUST ser omitido. Cada item SHALL conter `code`, `labelKey` (chave i18n, nunca texto traduzido), `route`, `icon`, `placement` e `children`.

#### Scenario: Usuário comum vê apenas menus permitidos

- **WHEN** um usuário apenas com papel `User` consulta seus menus
- **THEN** a resposta inclui os menus dos módulos do app permitidos a esse papel
- **AND** não inclui o menu de administração, que exige permissão administrativa

#### Scenario: Administrador vê menu de administração

- **WHEN** um usuário com papel `SystemAdministrator` consulta seus menus
- **THEN** a resposta inclui o menu de administração

#### Scenario: Menu inativo não é exibido

- **WHEN** um item de menu está marcado como inativo
- **THEN** ele não aparece para nenhum usuário, independentemente de permissões
