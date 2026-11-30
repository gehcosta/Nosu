## Purpose

Autenticar usuários por e-mail e senha e manter sua sessão de navegação segura por meio de access tokens JWT de curta duração e refresh tokens rotativos, com sessões rastreáveis, revogáveis e protegidas contra força bruta e roubo de token.

## ADDED Requirements

### Requirement: Login com e-mail e senha

O sistema SHALL autenticar um usuário ativo por `POST /api/v1/auth/login` com e-mail e senha (AUTH-03). Em caso de sucesso, o sistema SHALL:

- criar uma nova **sessão** registrando data de criação, data de expiração, endereço IP de origem e user agent;
- responder `200 OK` com `accessToken`, `tokenType` = `"Bearer"`, `accessTokenExpiresAt` (ISO 8601 UTC) e um resumo do usuário (`id`, `email`, `displayName`);
- entregar o refresh token **exclusivamente** em cookie `httpOnly`, `Secure`, `SameSite=Strict`, com `Path=/api/v1/auth` e expiração igual à do refresh token, nunca no corpo da resposta;
- registrar a data do último login.

#### Scenario: Login bem-sucedido

- **WHEN** um usuário ativo envia e-mail e senha corretos
- **THEN** o sistema responde `200` com `accessToken`, `tokenType` "Bearer" e `accessTokenExpiresAt` 15 minutos à frente
- **AND** a resposta define o cookie de refresh token com os atributos `HttpOnly`, `Secure`, `SameSite=Strict` e `Path=/api/v1/auth`
- **AND** o corpo da resposta não contém o refresh token

#### Scenario: Cada login cria uma sessão independente

- **WHEN** o mesmo usuário faz login em dois navegadores diferentes
- **THEN** duas sessões distintas e simultaneamente válidas são criadas

### Requirement: Resposta genérica para falhas de login

O sistema MUST responder `401` com o mesmo código `Identity.Auth.InvalidCredentials` e a mesma mensagem para e-mail inexistente, senha incorreta, senha acima do limite máximo permitido, conta bloqueada temporariamente ou conta desativada, de modo a não revelar se o e-mail está cadastrado. O tempo de resposta para e-mail inexistente ou entrada rejeitada antes do hash real MUST ser equivalente ao de senha incorreta (executando verificação contra um hash fantasma de tamanho fixo), e entradas excessivamente longas MUST NOT ser processadas pelo algoritmo de hash para evitar exaustão de memória/CPU.

#### Scenario: E-mail inexistente

- **WHEN** alguém tenta login com um e-mail não cadastrado
- **THEN** o sistema responde `401` com o código `Identity.Auth.InvalidCredentials`

#### Scenario: Senha incorreta

- **WHEN** alguém tenta login com e-mail cadastrado e senha errada
- **THEN** o sistema responde `401` com o mesmo código e mensagem do cenário de e-mail inexistente

### Requirement: Bloqueio temporário por tentativas falhas

Após **5** tentativas de login com senha incorreta para a mesma conta dentro de uma janela de **15 minutos**, o sistema SHALL bloquear a conta por **15 minutos** (RN-AUTH-03). Durante o bloqueio, login com a senha correta MUST falhar com a resposta genérica. Falhas mais antigas que a janela não contam. Um login bem-sucedido SHALL zerar o contador de falhas.

#### Scenario: Quinta falha bloqueia a conta

- **WHEN** ocorrem 5 tentativas com senha errada para a mesma conta em menos de 15 minutos
- **THEN** a conta fica bloqueada por 15 minutos
- **AND** é registrado um evento de segurança de bloqueio

#### Scenario: Senha correta durante o bloqueio

- **WHEN** a conta está bloqueada e o usuário informa a senha correta
- **THEN** o sistema responde `401` com o código `Identity.Auth.InvalidCredentials` e nenhuma sessão é criada

#### Scenario: Login após o fim do bloqueio

- **WHEN** passam 15 minutos desde o bloqueio e o usuário informa a senha correta
- **THEN** o login é bem-sucedido e o contador de falhas é zerado

#### Scenario: Falhas fora da janela não acumulam

- **WHEN** ocorrem 4 falhas, passam mais de 15 minutos e ocorre mais 1 falha
- **THEN** a conta não é bloqueada

### Requirement: Conteúdo e validação do access token

O access token SHALL ser um JWT assinado, com validade de **15 minutos** (RN-AUTH-04), emissor e audiência configurados, contendo apenas as claims `sub` (id do usuário), `email`, `jti` (id único do token), `sid` (id da sessão), `iat`, `nbf` e `exp`. O token MUST NOT conter senha, permissões, papéis de residência nem a residência ativa (escopo de residência continua vindo da rota — ADR-0007). O sistema MUST rejeitar com `401` tokens expirados, com assinatura inválida, emissor/audiência diferentes ou algoritmo diferente do configurado (incluindo `alg: none`).

#### Scenario: Claims mínimas

- **WHEN** um access token é emitido no login
- **THEN** ele contém `sub`, `email`, `jti`, `sid`, `iat`, `nbf` e `exp`, e nenhuma outra informação pessoal

#### Scenario: Token expirado

- **WHEN** uma requisição usa um access token emitido há mais de 15 minutos (considerando tolerância máxima de 30 segundos de relógio)
- **THEN** o sistema responde `401`

#### Scenario: Token adulterado

- **WHEN** uma requisição usa um access token com payload alterado ou assinado com outra chave
- **THEN** o sistema responde `401`

#### Scenario: Token sem assinatura

- **WHEN** uma requisição usa um token com cabeçalho `alg: none`
- **THEN** o sistema responde `401`

### Requirement: Requisições autenticadas exigem sessão ativa

Para **toda** requisição com access token válido, o sistema MUST consultar o estado atual da sessão indicada em `sid` (sem cache entre requisições) e confirmar que ela existe, pertence ao usuário de `sub`, não foi revogada, não expirou e que o usuário continua ativo. Caso contrário, o sistema MUST responder `401` imediatamente, mesmo que o access token ainda não tenha expirado. Assim, logout, troca de senha, detecção de reuso ou desativação do usuário cortam o acesso na hora.

#### Scenario: Sessão revogada com token ainda válido

- **WHEN** o usuário faz logout e, no instante seguinte, reutiliza o access token anterior (ainda dentro dos 15 minutos)
- **THEN** o sistema responde `401` imediatamente

#### Scenario: Usuário desativado

- **WHEN** um usuário com sessão ativa é desativado
- **THEN** a próxima requisição autenticada desse usuário recebe `401`

### Requirement: Renovação de sessão com refresh token rotativo

O sistema SHALL renovar a sessão por `POST /api/v1/auth/refresh` usando o refresh token recebido no cookie (AUTH-04). O refresh token MUST ser um valor opaco de ao menos 256 bits gerado por fonte criptograficamente segura, armazenado **apenas como hash**, com validade de **30 dias**. Cada uso bem-sucedido SHALL:

- marcar o refresh token apresentado como utilizado (ele nunca mais será aceito);
- emitir um novo refresh token na mesma sessão (cookie substituído) e um novo access token;
- estender a expiração da sessão para a expiração do novo refresh token.

Refresh token ausente, desconhecido, expirado, de sessão já revogada ou pertencente a usuário desativado/excluído MUST resultar em `401` com o código `Identity.Auth.InvalidRefreshToken` e o cookie de refresh MUST ser removido na resposta (revogando a sessão caso o usuário tenha sido desativado).

#### Scenario: Renovação válida

- **WHEN** o cliente chama a renovação com um refresh token válido no cookie e o usuário está ativo
- **THEN** o sistema responde `200` com novo `accessToken` e `accessTokenExpiresAt`
- **AND** substitui o cookie por um novo refresh token diferente do anterior

#### Scenario: Refresh token expirado

- **WHEN** o refresh token apresentado foi emitido há mais de 30 dias
- **THEN** o sistema responde `401` com o código `Identity.Auth.InvalidRefreshToken` e remove o cookie

#### Scenario: Renovação bloqueada para usuário desativado

- **WHEN** o usuário foi desativado e o cliente tenta renovar a sessão com um refresh token ainda dentro do prazo
- **THEN** o sistema revoga a sessão, responde `401` com o código `Identity.Auth.InvalidRefreshToken` e remove o cookie

#### Scenario: Cookie ausente

- **WHEN** a renovação é chamada sem cookie de refresh token
- **THEN** o sistema responde `401` com o código `Identity.Auth.InvalidRefreshToken`

#### Scenario: Refresh token persistido apenas como hash

- **WHEN** um refresh token é emitido
- **THEN** o banco contém apenas seu hash, e o valor original não pode ser recuperado a partir dos dados armazenados

### Requirement: Detecção de reuso de refresh token

Se um refresh token **já utilizado anteriormente** (`used`) for apresentado novamente, o sistema MUST tratar o evento como possível roubo: revogar a sessão inteira na hora (todos os refresh tokens dela, inclusive o mais recente), responder `401` com o código `Identity.Auth.InvalidRefreshToken`, remover o cookie e registrar um evento de segurança `RefreshTokenReuseDetected` (RN-AUTH-04). Tokens nunca utilizados de uma sessão já encerrada por logout não constituem reuso e MUST apenas responder `401` sem gerar falso alerta de roubo.

#### Scenario: Reuso de token antigo

- **WHEN** o refresh token A é usado e gera o token B, e depois alguém apresenta o token A novamente
- **THEN** o sistema responde `401` e revoga a sessão
- **AND** a tentativa seguinte de usar o token B também recebe `401`
- **AND** access tokens dessa sessão passam a ser rejeitados

### Requirement: Logout com corte imediato de acesso

O sistema SHALL encerrar a sessão na hora por `POST /api/v1/auth/logout` (AUTH-05), identificando-a pelo refresh token do cookie e/ou pela claim `sid` de um access token válido enviado em `Authorization: Bearer`. A operação SHALL revogar imediatamente a sessão identificada e todos os seus refresh tokens, remover o cookie e responder `204 No Content`. Assim que o logout responde, qualquer uso seguinte do access token daquela sessão MUST receber `401` imediatamente, sem esperar a expiração dos 15 minutos. A operação MUST ser idempotente e responder `204` mesmo sem cookie, sem cabeçalho `Authorization` ou com tokens já inválidos, sem revelar o estado da sessão.

#### Scenario: Logout com sessão ativa corta o acesso na hora

- **WHEN** o usuário chama o logout com cookie de refresh válido
- **THEN** o sistema responde `204`, remove o cookie e revoga a sessão imediatamente
- **AND** tanto a renovação com aquele refresh token quanto qualquer chamada imediata com o access token daquela sessão recebem `401`

#### Scenario: Logout enviando apenas o access token sem cookie

- **WHEN** o cliente chama o logout sem o cookie de refresh, mas com `Authorization: Bearer <access token válido>`
- **THEN** o sistema responde `204` e revoga imediatamente a sessão indicada em `sid`
- **AND** a chamada seguinte com esse mesmo access token recebe `401`

#### Scenario: Logout repetido

- **WHEN** o logout é chamado novamente sem cookie ou com sessão já revogada
- **THEN** o sistema responde `204`

#### Scenario: Logout não afeta outras sessões

- **WHEN** o usuário tem sessões em dois navegadores e faz logout em um deles
- **THEN** a sessão do outro navegador continua válida

### Requirement: Proteção das rotas de autenticação

As rotas públicas de cadastro, login e renovação MUST ser protegidas pela política estrita de limite de requisições por endereço IP real do cliente, e as rotas de logout e alteração de senha MUST ser protegidas pela política de escrita da API, respondendo `429 Too Many Requests` em formato ProblemDetails quando excedido (RNF-07, RNF-18). Requisições a essas rotas MUST NOT ter corpo, cabeçalho `Authorization` ou `Cookie` registrados em log, e respostas `401` de token inválido MUST NOT expor mensagens internas de exceção de criptografia/validação.

#### Scenario: Excesso de tentativas de login por IP

- **WHEN** um mesmo IP envia mais requisições de login do que o limite configurado na janela
- **THEN** as requisições excedentes recebem `429 Too Many Requests`
