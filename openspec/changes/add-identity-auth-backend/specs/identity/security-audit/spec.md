## Purpose

Usar a identidade do usuário autenticado como base de rastreabilidade do Nōsu: registrar eventos de segurança de autenticação, correlacionar logs e traces com o usuário e preencher a auditoria das entidades, sem jamais expor dados sensíveis.

## ADDED Requirements

### Requirement: Registro de eventos de segurança

O sistema SHALL registrar, de forma persistente no schema `identity`, um evento de segurança para cada uma das ocorrências: cadastro de usuário (`UserRegistered`), login bem-sucedido (`LoginSucceeded`), login com falha (`LoginFailed`), bloqueio de conta (`AccountLockedOut`), renovação de sessão (`SessionRefreshed`), reuso de refresh token detectado (`RefreshTokenReuseDetected`), logout (`LoggedOut`), troca de senha (`PasswordChanged`), revogação de sessões por troca de senha (`SessionsRevoked`) e concessão de papel administrativo (`RoleAssigned`). Cada evento MUST conter tipo, instante em UTC, id do usuário (quando conhecido), id da sessão (quando houver), endereço IP de origem, user agent (truncado) e id de correlação da requisição. Para falhas de login com e-mail inexistente, o evento MUST ser registrado sem id de usuário e sem armazenar o e-mail informado.

#### Scenario: Login bem-sucedido gera evento

- **WHEN** um usuário faz login com sucesso
- **THEN** é registrado um evento `LoginSucceeded` com o id do usuário, o id da nova sessão, IP, user agent, id de correlação e instante UTC

#### Scenario: Falha de login com e-mail inexistente

- **WHEN** alguém tenta login com e-mail não cadastrado
- **THEN** é registrado um evento `LoginFailed` sem id de usuário e sem o e-mail informado

#### Scenario: Reuso de refresh token gera evento

- **WHEN** o sistema detecta reuso de refresh token
- **THEN** é registrado um evento `RefreshTokenReuseDetected` com o id do usuário e da sessão revogada

### Requirement: Eventos de segurança sem dados sensíveis e imutáveis

Eventos de segurança MUST NOT conter senha, hash de senha, access token, refresh token, hash de refresh token, cabeçalhos `Authorization`/`Cookie` nem corpo de requisições de autenticação. Eventos são somente de inclusão: o sistema MUST NOT oferecer operação para alterá-los ou excluí-los pela API.

#### Scenario: Evento não contém segredos

- **WHEN** qualquer evento de segurança é registrado
- **THEN** seus campos e metadados não contêm senha, tokens ou seus hashes

### Requirement: Correlação de logs e traces com o usuário

Durante o processamento de uma requisição autenticada, todos os registros de log estruturado SHALL incluir as propriedades `UserId` e `SessionId`, além do `CorrelationId` já existente, e o trace da requisição SHALL receber o identificador do usuário como atributo. Em requisições anônimas essas propriedades MUST estar ausentes. Logs MUST NOT conter e-mail em falhas de login, senhas, tokens ou cabeçalhos `Authorization`/`Cookie` (Seção 7 do AGENTS.md).

#### Scenario: Log de requisição autenticada

- **WHEN** um usuário autenticado faz uma requisição que gera logs
- **THEN** cada registro de log dessa requisição contém `UserId` e `SessionId` do usuário

#### Scenario: Log de requisição anônima

- **WHEN** uma requisição anônima gera logs
- **THEN** os registros não contêm `UserId` nem `SessionId`

### Requirement: Auditoria de autoria nas entidades

Entidades auditáveis de qualquer módulo SHALL ter `created_by`/`updated_by` preenchidos com o id do usuário autenticado que executou a operação, e `created_at`/`updated_at` com o instante UTC obtido do relógio da aplicação (RNF-16). Operações anônimas (ex.: o próprio cadastro) SHALL gravar `created_by` nulo.

#### Scenario: Alteração feita por usuário autenticado

- **WHEN** um usuário autenticado altera uma entidade auditável (ex.: troca a própria senha)
- **THEN** a entidade registra `updated_by` igual ao id desse usuário e `updated_at` com o instante UTC da operação

#### Scenario: Cadastro anônimo

- **WHEN** um visitante cria sua conta
- **THEN** o registro do usuário é criado com `created_at` preenchido e `created_by` nulo
