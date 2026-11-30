## Purpose

Permitir que um visitante crie sua conta no Nōsu com e-mail e senha forte, garantindo que credenciais sejam armazenadas de forma irreversível e que o usuário autenticado possa trocar a própria senha com segurança.

## ADDED Requirements

### Requirement: Cadastro de usuário com e-mail e senha

O sistema SHALL permitir que um visitante não autenticado crie uma conta informando nome de exibição, e-mail e senha (AUTH-01) por `POST /api/v1/auth/register`. O nome de exibição MUST ter entre 1 e 100 caracteres após remover espaços nas extremidades; o e-mail MUST ser um endereço válido de até 254 caracteres. Em caso de sucesso, o sistema SHALL responder `201 Created` com o identificador, e-mail e nome de exibição do usuário, sem emitir tokens e sem retornar a senha ou qualquer derivado dela. A conta é criada com status ativo e e-mail ainda não confirmado (a confirmação, AUTH-02, fica para fase seguinte).

#### Scenario: Cadastro válido

- **WHEN** um visitante envia nome "Ana", e-mail "ana@exemplo.com" e uma senha que atende à política
- **THEN** o sistema responde `201 Created` com `id`, `email` e `displayName`
- **AND** a resposta não contém senha, hash nem tokens

#### Scenario: Dados de cadastro inválidos

- **WHEN** um visitante envia e-mail malformado ou nome de exibição vazio
- **THEN** o sistema responde `400` em formato ProblemDetails com a lista de erros de validação por campo
- **AND** nenhuma conta é criada

#### Scenario: Cadastro sujeito a limite de requisições

- **WHEN** um mesmo IP excede o limite de requisições das rotas públicas de autenticação
- **THEN** o sistema responde `429 Too Many Requests` sem processar o cadastro

### Requirement: E-mail único sem diferenciar maiúsculas e minúsculas

O sistema SHALL garantir que cada e-mail pertença a no máximo uma conta não excluída, comparando e-mails sem diferenciar maiúsculas/minúsculas e ignorando espaços nas extremidades (RN-AUTH-01). O e-mail informado SHALL ser preservado para exibição, e a forma normalizada usada para unicidade e login.

#### Scenario: E-mail já cadastrado com outra capitalização

- **WHEN** já existe conta com "ana@exemplo.com" e um visitante tenta cadastrar " ANA@Exemplo.com "
- **THEN** o sistema responde `409 Conflict` com o código de erro `Identity.User.EmailAlreadyInUse`
- **AND** nenhuma nova conta é criada

#### Scenario: Login aceita qualquer capitalização

- **WHEN** a conta foi cadastrada como "Ana@Exemplo.com" e o usuário faz login com "ana@exemplo.com"
- **THEN** o e-mail é reconhecido como o mesmo da conta

### Requirement: Política de senha forte

Toda senha definida no cadastro ou na alteração de senha MUST atender simultaneamente a (RN-AUTH-02, revisada):

- comprimento mínimo de **8** e máximo de **128** caracteres;
- ao menos uma letra maiúscula;
- ao menos uma letra minúscula;
- ao menos um dígito numérico;
- ao menos um caractere especial (qualquer caractere imprimível que não seja letra, dígito ou espaço);
- espaços simples (` `) são permitidos em qualquer posição (suportando frases-senha) e a senha MUST NOT sofrer remoção automática de espaços (`trim`);
- não conter caracteres de controle nem outros caracteres de espaço em branco além do espaço simples (como tabulação ou quebra de linha);
- não constar na lista de senhas comuns/vazadas mantida pelo sistema (comparação sem diferenciar maiúsculas/minúsculas).

Ao violar a política, o sistema SHALL responder `400` em ProblemDetails listando **todas** as regras violadas, cada uma com um código estável (`Identity.Password.TooShort`, `Identity.Password.TooLong`, `Identity.Password.MissingUppercase`, `Identity.Password.MissingLowercase`, `Identity.Password.MissingDigit`, `Identity.Password.MissingSpecialCharacter`, `Identity.Password.InvalidCharacters`, `Identity.Password.TooCommon`), para que o front-end exiba mensagens traduzidas.

#### Scenario: Senha que atende a todas as regras

- **WHEN** a senha informada é "Casa#Nosu2026" ou a frase-senha "Minha Casa # Nosu 2026"
- **THEN** a política é considerada atendida

#### Scenario: Senha com espaços é aceita sem corte

- **WHEN** o usuário cadastra a senha com espaços " Cafe # Forte 2026 "
- **THEN** o cadastro é aceito com os espaços preservados
- **AND** tentar autenticar depois sem os espaços ("Cafe # Forte 2026") falha com `401`

#### Scenario: Senha sem maiúscula e sem caractere especial

- **WHEN** a senha informada é "casanosu 2026" (apenas letras minúsculas, espaço e dígitos)
- **THEN** o sistema responde `400` contendo os códigos `Identity.Password.MissingUppercase` e `Identity.Password.MissingSpecialCharacter`

#### Scenario: Senha acima do limite máximo

- **WHEN** a senha informada tem 129 caracteres, mesmo atendendo às demais regras
- **THEN** o sistema responde `400` contendo o código `Identity.Password.TooLong`

#### Scenario: Senha abaixo do limite mínimo

- **WHEN** a senha informada é "Ab1#xyz" (7 caracteres)
- **THEN** o sistema responde `400` contendo o código `Identity.Password.TooShort`

#### Scenario: Senha com caractere de controle

- **WHEN** a senha informada contém quebra de linha ou tabulação
- **THEN** o sistema responde `400` contendo o código `Identity.Password.InvalidCharacters`

#### Scenario: Senha comum

- **WHEN** a senha informada atende às regras de composição mas consta na lista de senhas comuns (ex.: "Password@123")
- **THEN** o sistema responde `400` contendo o código `Identity.Password.TooCommon`

### Requirement: Armazenamento irreversível de senha

O sistema MUST armazenar apenas um hash **Argon2id** da senha, calculado com salt criptograficamente aleatório e exclusivo por hash (mínimo 128 bits) e com os parâmetros de custo registrados junto ao hash, de modo que possam ser elevados no futuro sem invalidar contas existentes. A senha em texto plano MUST NOT ser persistida, registrada em log, incluída em eventos, mensagens de erro ou respostas da API. A verificação de senha MUST usar comparação em tempo constante.

#### Scenario: Senhas iguais geram hashes diferentes

- **WHEN** dois usuários se cadastram com a mesma senha
- **THEN** os hashes armazenados são diferentes entre si
- **AND** nenhum deles contém a senha em texto plano

#### Scenario: Hash identifica algoritmo e parâmetros

- **WHEN** uma senha é armazenada
- **THEN** o valor persistido identifica o algoritmo Argon2id, seus parâmetros de memória, iterações e paralelismo, o salt e o hash

#### Scenario: Hash com parâmetros antigos é atualizado no login

- **WHEN** um usuário faz login com sucesso e seu hash foi gerado com parâmetros de custo inferiores aos atuais
- **THEN** o sistema recalcula e substitui o hash com os parâmetros atuais

### Requirement: Alteração de senha pelo usuário autenticado

O usuário autenticado SHALL poder alterar a própria senha (AUTH-09) por `POST /api/v1/auth/change-password`, informando a senha atual e a nova senha. A nova senha MUST atender à política de senha forte e MUST ser diferente da atual. Em caso de sucesso, o sistema SHALL responder `204 No Content`, registrar a data da troca, **revogar todas as demais sessões** do usuário e manter apenas a sessão que fez a requisição.

#### Scenario: Troca de senha válida

- **WHEN** um usuário autenticado informa a senha atual correta e uma nova senha válida
- **THEN** o sistema responde `204`
- **AND** a nova senha passa a ser exigida no login e a antiga deixa de funcionar
- **AND** as demais sessões do usuário são revogadas na hora (tanto seus refresh tokens quanto seus access tokens passam a receber `401`), enquanto a sessão atual continua válida

#### Scenario: Senha atual incorreta

- **WHEN** um usuário autenticado informa a senha atual errada
- **THEN** o sistema responde `400` com o código `Identity.User.InvalidCurrentPassword`
- **AND** a senha não é alterada

#### Scenario: Nova senha igual à atual

- **WHEN** a nova senha informada é idêntica à senha atual
- **THEN** o sistema responde `400` com o código `Identity.Password.SameAsCurrent`

#### Scenario: Troca de senha sem autenticação

- **WHEN** a requisição é feita sem access token válido
- **THEN** o sistema responde `401`
