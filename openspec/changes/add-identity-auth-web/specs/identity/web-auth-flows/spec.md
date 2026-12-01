## Purpose

Oferecer no aplicativo mobile web os fluxos completos e acessíveis de cadastro, login, recuperação/redefinição e alteração de senha, a hidratação de privilégios e menus RBAC com guardas de rota e a tela temporária de diagnóstico da sessão pós-login.

## ADDED Requirements

### Requirement: Telas mobile-first de cadastro, login, recuperação e alteração de senha

O aplicativo web SHALL disponibilizar telas responsivas projetadas a partir de **360 px** de largura, com alvos interativos mínimos de **44 px**, atributos de acessibilidade e textos exclusivamente via internacionalização `pt-BR`, cobrindo:

- **Cadastro (`/(auth)/sign-up`, `AUTH-01`)**: valida nome de exibição (1 a 100 caracteres após remover espaços nas pontas), e-mail válido (até 254 caracteres) e senha forte aderente a `RN-AUTH-02` (8 a 128 caracteres, preservando espaços simples sem `trim`, exigindo maiúscula, minúscula, dígito, especial imprimível e ausência de caracteres de controle); após `201 Created`, conduz o usuário à tela de login com o e-mail pré-preenchido e sem reter a senha.
- **Login (`/(auth)/sign-in`, `AUTH-03`)**: valida e-mail válido e senha não vazia (sem impor regras de composição da política nova e sem remover espaços da senha informada); bloqueia submissões duplicadas enquanto aguarda resposta e, após `200 OK`, armazena o access token em memória, hidrata privilégios/menus e navega para `(app)`.
- **Esqueci minha senha (`/(auth)/forgot-password`, `AUTH-06`)**: valida o e-mail informado e, após `202 Accepted`, apresenta mensagem neutra de confirmação idêntica para qualquer e-mail (`RN-AUTH-06`).
- **Redefinir senha (`/(auth)/reset-password`, `AUTH-07`)**: lê o token de uso único recebido pelo link, remove o parâmetro sensível da barra de endereço/histórico de navegação, valida a nova senha e sua confirmação conforme `RN-AUTH-02` e, após `204 No Content`, redireciona para o login exibindo confirmação de sucesso.
- **Alterar senha autenticado (`AUTH-09`)**: exige senha atual não vazia e nova senha aderente a `RN-AUTH-02` e distinta da atual; após `204 No Content`, mantém a sessão atual ativa e informa que eventuais outras sessões foram encerradas (`RN-AUTH-07`).

#### Scenario: Cadastro preserva espaços na frase-senha e encaminha para login

- **WHEN** um visitante preenche nome, e-mail e uma frase-senha válida com espaços simples como " Minha Casa # 2026 " e confirma o cadastro
- **THEN** o cliente envia a senha sem cortar espaços, recebe `201 Created` e navega para a tela de login sem armazenar a senha

#### Scenario: Tentativa de cadastro com e-mail já utilizado informa conflito em pt-BR

- **WHEN** um visitante tenta se cadastrar com um e-mail já registrado (`409 Identity.User.EmailAlreadyInUse`)
- **THEN** a tela exibe mensagem amigável em `pt-BR` indicando que o e-mail já está em uso

#### Scenario: Login preserva espaços e evita submissões concorrentes

- **WHEN** o usuário envia o formulário de login em uma conexão móvel lenta
- **THEN** o botão de ação permanece em estado de carregamento impedindo cliques repetidos e a senha é enviada exatamente como digitada

#### Scenario: Recuperação e redefinição completam o ciclo sem vazar o token na URL

- **WHEN** o usuário solicita recuperação em `/(auth)/forgot-password` e abre o link em `/(auth)/reset-password?token=...` definindo nova senha forte
- **THEN** o token é removido da URL visível do navegador, a senha é redefinida com `204` e o usuário é encaminhado ao login

#### Scenario: Alteração de senha logado mantém a sessão corrente

- **WHEN** o usuário autenticado informa sua senha atual correta e uma nova senha válida diferente da atual
- **THEN** a operação conclui com `204`, os campos de senha são limpos da tela e a sessão atual permanece autenticada

### Requirement: Mapeamento integral de códigos ProblemDetails para mensagens pt-BR

Todo erro HTTP retornado pela API em formato ProblemDetails (`400`, `401`, `403`, `409`, `429`, `5xx`) MUST ser traduzido para mensagens claras em `pt-BR` a partir dos códigos estáveis (`Identity.User.*`, `Identity.Password.*`, `Identity.Auth.*`, `RateLimit.Exceeded`, `Server.Failure`) e do mapa `errors` de validação. Mensagens internas em inglês, detalhes técnicos de infraestrutura ou pilhas de erro MUST NOT ser exibidos ao usuário; em falhas inesperadas (`5xx` ou erro de rede), a interface SHALL exibir mensagem genérica em `pt-BR` (exibindo apenas o `traceId` quando disponível para diagnóstico). Em `429 Too Many Requests`, a interface SHALL orientar o usuário a aguardar antes de tentar novamente.

#### Scenario: Múltiplas regras de senha violadas são apresentadas em pt-BR

- **WHEN** a API ou a validação do formulário rejeita uma senha por faltar letra maiúscula e caractere especial ou por ser senha comum (`Identity.Password.TooCommon`)
- **THEN** o usuário visualiza todas as mensagens correspondentes em `pt-BR`

#### Scenario: Falha de login ou conta bloqueada mantém mensagem genérica contra enumeração

- **WHEN** a API responde `401` com `Identity.Auth.InvalidCredentials` (seja por e-mail inexistente, senha incorreta ou bloqueio temporário `RN-AUTH-03`)
- **THEN** a tela apresenta a mesma mensagem genérica em `pt-BR` sem revelar qual condição ocorreu

#### Scenario: Erro inesperado 500 não expõe mensagem crua

- **WHEN** uma chamada falha com `500` contendo `traceId`
- **THEN** o usuário vê apenas uma mensagem genérica amigável em `pt-BR` e nenhuma descrição interna em inglês

### Requirement: Hidratação de privilégios RBAC e guardas de rota sem flash de conteúdo protegido

Durante a inicialização do aplicativo e logo após o login, o cliente SHALL hidratar `GET /api/v1/auth/me` e `GET /api/v1/auth/me/menus` (`AUTH-12`) antes de renderizar rotas autenticadas. Enquanto o estado inicial da sessão estiver em resolução, o aplicativo MUST exibir um estado neutro de inicialização sem montar nem exibir conteúdo de rotas privadas para visitantes. Visitantes não autenticados que acessarem qualquer rota fora de `(auth)` MUST ser redirecionados para `/(auth)/sign-in`. Usuários autenticados que acessarem rotas públicas de `(auth)` MUST ser redirecionados diretamente para `(app)` (mantendo o redirecionamento automático para `(onboarding)` desativado enquanto o módulo de residências não existir). Os papéis (`User`, `SystemAdministrator`) e permissões efetivas retornados por `/auth/me` SHALL governar reativamente a visibilidade de menus e o bloqueio de navegação a rotas restritas no cliente, preservando o servidor como barreira autoritativa (`RN-AUTH-10`, `RN-PERM-02`).

#### Scenario: Acesso direto a rota privada sem sessão bloqueia renderização e redireciona

- **WHEN** um visitante sem sessão válida abre diretamente a URL `/` ou qualquer rota de `(app)`
- **THEN** nenhum dado ou layout privado é exibido e o navegador redireciona para `/(auth)/sign-in`

#### Scenario: Usuário autenticado que abre tela de login é levado para a área autenticada

- **WHEN** um usuário já autenticado navega para `/(auth)/sign-in` ou `/(auth)/sign-up`
- **THEN** a guarda de rotas o redireciona automaticamente para `(app)`

#### Scenario: Elevação para SystemAdministrator reflete privilégios e menus sem novo login

- **WHEN** um usuário autenticado com papel `User` recebe o papel `SystemAdministrator` no banco e os dados de `/auth/me` e `/auth/me/menus` são revalidados
- **THEN** o aplicativo passa a exibir imediatamente o papel `SystemAdministrator`, as permissões administrativas (`identity.users.read`, `identity.users.manage`, `identity.roles.manage`, `identity.security-events.read`) e o grupo de menu `admin`, sem exigir novo login

### Requirement: Tela branca temporária de diagnóstico pós-login

Enquanto os módulos de negócio não forem implementados, a rota inicial autenticada `(app)` SHALL renderizar uma tela temporária minimalista de fundo branco dedicada ao diagnóstico e à comprovação ponta a ponta da sessão autenticada em mobile web. Essa tela SHALL apresentar:

- identificação do usuário autenticado (`id`, `displayName`, `email`, `isEmailConfirmed`, `createdAt`);
- papéis ativos na plataforma (destacando visualmente o nível máximo `SystemAdministrator` quando presente) e lista das permissões efetivas;
- árvore de menus autorizados retornada por `/auth/me/menus` (código, rótulo traduzido via `labelKey`, rota e posicionamento);
- diagnóstico temporal da sessão contendo instante UTC/local de expiração do access token (`accessTokenExpiresAt`), contagem regressiva atualizada em tempo real, status da sessão em memória e resultado de auditoria local confirmando ausência de tokens em `localStorage`, `sessionStorage` e `document.cookie`;
- trilha cronológica em memória dos eventos ocorridos na aba atual (boot/hidratação, login, renovação automática ou manual, revalidação de privilégios e alteração de senha) com horários e status;
- ações interativas acessíveis para executar manualmente: **Renovar Sessão** (`/auth/refresh`), **Revalidar Privilégios e Menus** (`/auth/me` + `/auth/me/menus`), **Alterar Senha** (`/auth/change-password`) e **Encerrar Sessão** (`/auth/logout`).

A tela de diagnóstico MUST NOT exibir em tela, copiar para área de transferência nem registrar no console o access token bruto, o refresh token ou senhas.

#### Scenario: Pós-login exibe painel branco de diagnóstico sem expor segredos

- **WHEN** um usuário conclui o login com sucesso
- **THEN** é levado para a tela branca de diagnóstico exibindo seus dados, papéis, permissões, menus, contagem regressiva de `accessTokenExpiresAt` e auditoria de armazenamento limpa
- **AND** nenhum JWT bruto ou segredo aparece na tela nem no console

#### Scenario: Renovação manual na tela branca atualiza expiração e registra log de sessão

- **WHEN** o usuário aciona "Renovar Sessão" na tela de diagnóstico
- **THEN** o cliente chama `POST /api/v1/auth/refresh`, atualiza `accessTokenExpiresAt` em memória, reinicia a contagem regressiva e adiciona uma entrada de sucesso no log visual da sessão

#### Scenario: Logout pela tela de diagnóstico encerra acesso no servidor e limpa cliente

- **WHEN** o usuário aciona "Encerrar Sessão" na tela de diagnóstico
- **THEN** o cliente chama `POST /api/v1/auth/logout`, revoga a sessão imediatamente no servidor, apaga memória e cache local e redireciona para `/(auth)/sign-in`
