## Purpose

Garantir que o ciclo de vida da sessão autenticada no navegador mobile e desktop web mantenha tokens protegidos contra roubo por XSS, CSRF, condições de corrida entre abas e vazamento residual de dados após o encerramento do acesso.

## ADDED Requirements

### Requirement: Credenciais mantidas exclusivamente em memória no navegador

No aplicativo web, o access token e seus metadados de expiração MUST permanecer exclusivamente em memória volátil da aba em execução (`ADR-0006`, `RN-AUTH-04`). O cliente web MUST NOT gravar access token, refresh token, senha ou código de recuperação em `localStorage`, `sessionStorage`, `IndexedDB`, Cache Storage ou cookies legíveis por script (`document.cookie`), e MUST NOT registrar esses valores no console ou em relatórios de erro. O refresh token MUST trafegar unicamente por cookie `HttpOnly`, `Secure`, `SameSite=Strict` restrito a `/api/v1/auth`.

#### Scenario: Autenticação não deixa tokens em armazenamentos persistentes do navegador

- **WHEN** um usuário conclui login ou renovação de sessão no navegador mobile web
- **THEN** `localStorage`, `sessionStorage` e `document.cookie` não contêm nenhum access token, refresh token ou credencial
- **AND** as requisições autenticadas subsequentes recebem `Authorization: Bearer` a partir do estado em memória

#### Scenario: Recarregamento de página reconstrói sessão apenas via cookie HttpOnly

- **WHEN** o usuário recarrega a aba do navegador estando com sessão válida
- **THEN** o aplicativo obtém um novo access token em memória por `POST /api/v1/auth/refresh` usando apenas o cookie `HttpOnly`, sem ler tokens de armazenamento local

### Requirement: Renovação silenciosa coordenada contra corrida e falso positivo de reuso

Ao iniciar o aplicativo sem access token em memória ou ao receber `401` em chamada autenticada (exceto nas rotas públicas de login, cadastro, recuperação de senha e na própria rota de refresh), o cliente web SHALL acionar `POST /api/v1/auth/refresh` com envio de credenciais (`AUTH-04`). Múltiplas requisições autenticadas concorrentes na mesma aba que recebam `401` MUST compartilhar uma única operação de renovação em voo (_single-flight_) e repetir sua chamada original no máximo uma vez após obter o novo access token. Quando houver múltiplas abas abertas no mesmo navegador, a execução do refresh MUST ser serializada entre abas para impedir que duas abas enviem simultaneamente o mesmo refresh token rotativo e disparem revogação por reuso (`RN-AUTH-04`). Caso a renovação retorne `401`, o cliente MUST encerrar a sessão local imediatamente sem nova tentativa.

#### Scenario: Chamadas paralelas com access token expirado executam apenas um refresh

- **WHEN** três requisições autenticadas falham simultaneamente com `401` por expiração do access token
- **THEN** o cliente executa apenas uma chamada a `POST /api/v1/auth/refresh` e repete as três requisições uma única vez com o novo token

#### Scenario: Múltiplas abas não provocam revogação acidental por rotação concorrente

- **WHEN** duas abas abertas do mesmo navegador precisam renovar a sessão ao mesmo tempo
- **THEN** as renovações são coordenadas sequencialmente sem reenviar um refresh token já rotacionado e ambas permanecem autenticadas

#### Scenario: Falha definitiva no refresh encerra a sessão sem loop

- **WHEN** `POST /api/v1/auth/refresh` responde `401` (cookie ausente, expirado ou sessão revogada)
- **THEN** o cliente não repete a requisição falha, limpa a sessão local e redireciona para a tela de login

### Requirement: Expurgo integral pós-acesso e propagação imediata entre abas

Ao executar logout (`POST /api/v1/auth/logout`), ao sofrer invalidação de sessão (`401` irrecuperável em refresh) ou antes de autenticar um novo usuário, o cliente web MUST descartar atomicamente o access token em memória, os dados do usuário, papéis, permissões, menus e **todo o cache em memória de consultas de servidor** da sessão anterior, além de emitir um sinal sem dados sensíveis às demais abas abertas do mesmo navegador para que também limpem seu estado e redirecionem para o login na hora (`AUTH-05`, `RN-AUTH-09`). Se a chamada HTTP de logout falhar por indisponibilidade de rede, o expurgo local MUST ocorrer mesmo assim.

#### Scenario: Troca de usuário na mesma aba não expõe dados em cache da sessão anterior

- **WHEN** o usuário A encerra sua sessão e o usuário B faz login na mesma aba sem recarregar o navegador
- **THEN** nenhum dado de perfil, privilégio, menu ou consulta da sessão de A permanece em memória ou visível para B

#### Scenario: Logout em uma aba desconecta imediatamente outra aba aberta

- **WHEN** o usuário possui duas abas autenticadas no mesmo navegador e aciona logout em uma delas
- **THEN** a segunda aba descarta seu estado em memória imediatamente e redireciona para a tela de login sem trafegar tokens entre as abas

#### Scenario: Falha de rede durante logout ainda garante bloqueio local pós-acesso

- **WHEN** o usuário aciona logout enquanto a conexão de rede está indisponível
- **THEN** o cliente zera a memória e o cache local imediatamente e impede a permanência em rotas autenticadas

### Requirement: Defesa anti-CSRF em rotas baseadas em cookie e cabeçalhos de segurança web

Os endpoints que consomem ou removem o cookie `HttpOnly` de sessão (`POST /api/v1/auth/refresh` e `POST /api/v1/auth/logout`) MUST validar que a requisição contenha o cabeçalho explícito de cliente da aplicação e, sempre que `Origin` estiver presente, que pertença exclusivamente à mesma origem da aplicação ou às origens locais explicitamente permitidas em desenvolvimento, respondendo `403 Forbidden` em formato ProblemDetails caso contrário. Em ambiente de desenvolvimento, qualquer política de CORS com credenciais MUST restringir-se a origens exatas configuradas (proibido curinga `*`). As respostas da aplicação web e da API MUST incluir proteção contra clickjacking (`frame-ancestors 'none'` e `X-Frame-Options: DENY`), `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` restritiva e `Content-Security-Policy` ativa na entrega web.

#### Scenario: Requisição forjada de origem externa ou sem cabeçalho anti-CSRF é bloqueada

- **WHEN** uma página em origem não autorizada (inclusive outro subdomínio) ou uma requisição sem o cabeçalho explícito da aplicação tenta acionar `POST /api/v1/auth/refresh` ou `POST /api/v1/auth/logout`
- **THEN** a API rejeita a chamada com `403 Forbidden` sem rotacionar nem revogar indevidamente o cookie legítimo

#### Scenario: Entrega web publica cabeçalhos contra clickjacking e XSS

- **WHEN** o navegador carrega o aplicativo mobile web ou recebe respostas da API
- **THEN** os cabeçalhos impedem incorporação em `iframe` (`X-Frame-Options: DENY` / `frame-ancestors 'none'`) e desativam inferência insegura de tipo (`nosniff`)
