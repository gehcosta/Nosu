## Purpose

Permitir que um usuário que esqueceu sua senha solicite e conclua a redefinição por link de uso único com validade curta, sem permitir enumeração de contas e revogando imediatamente todas as sessões ativas ao definir a nova credencial.

## ADDED Requirements

### Requirement: Solicitação de redefinição de senha sem enumeração de contas

O sistema SHALL expor o endpoint público `POST /api/v1/auth/forgot-password` protegido pela política estrita de limite de requisições de autenticação (`AUTH-06`). O endereço de e-mail informado MUST ser validado sintaticamente (até 254 caracteres); entradas malformadas MUST receber `400` em formato ProblemDetails. Para qualquer e-mail sintaticamente válido — pertença ele a uma conta ativa, a uma conta desativada/excluída ou a nenhuma conta — o sistema MUST responder `202 Accepted` com a mesma estrutura e tempo de resposta equivalente, de modo a impedir enumeração de contas por status ou análise temporal (`RN-AUTH-06`). Quando o e-mail corresponder a uma conta ativa e não excluída, o sistema SHALL invalidar eventuais tokens de redefinição pendentes anteriores daquela conta, gerar um novo token opaco de ao menos 256 bits de entropia criptográfica, persistir exclusivamente seu hash com validade de **1 hora** (`RN-AUTH-05`), despachar o e-mail contendo o link de redefinição e registrar um evento de segurança `PasswordResetRequested` sem incluir o token nem seu hash.

#### Scenario: Solicitação para conta ativa gera token único e envia instrução

- **WHEN** um visitante solicita recuperação para o e-mail de uma conta ativa
- **THEN** o sistema responde `202 Accepted`
- **AND** persiste apenas o hash de um novo token com expiração de 1 hora, despacha a mensagem de recuperação e grava o evento `PasswordResetRequested`

#### Scenario: Solicitação para e-mail inexistente ou conta inativa mantém resposta idêntica

- **WHEN** um visitante solicita recuperação para um e-mail não cadastrado ou pertencente a conta desativada/excluída
- **THEN** o sistema responde `202 Accepted` com o mesmo formato e sem revelar a inexistência ou o estado da conta
- **AND** nenhum token é emitido nem e-mail é enviado, e nenhum e-mail inexistente é persistido em trilha de auditoria

#### Scenario: Nova solicitação invalida token anterior ainda pendente

- **WHEN** um usuário solicita recuperação duas vezes seguidas para a mesma conta ativa
- **THEN** o primeiro token deixa de ser aceito imediatamente e apenas o segundo permanece válido até expirar

#### Scenario: E-mail malformado é rejeitado na entrada

- **WHEN** um visitante envia um endereço de e-mail vazio ou sintaticamente inválido
- **THEN** o sistema responde `400` em formato ProblemDetails com o código `Identity.User.InvalidEmail`

#### Scenario: Excesso de solicitações por IP sofre bloqueio de taxa

- **WHEN** um mesmo endereço IP excede o limite configurado da política `auth`
- **THEN** o sistema responde `429 Too Many Requests` em formato ProblemDetails

### Requirement: Redefinição de senha com token de uso único e revogação global de sessões

O sistema SHALL expor o endpoint público `POST /api/v1/auth/reset-password` protegido pela política estrita de limite de requisições (`AUTH-07`), recebendo o token de recuperação e a nova senha. A nova senha MUST atender integralmente à política de senha forte (`RN-AUTH-02`: 8 a 128 caracteres, espaços simples permitidos sem remoção automática, ao menos uma maiúscula, uma minúscula, um dígito e um caractere especial imprimível, sem caracteres de controle e fora da lista de senhas comuns). O token apresentado MUST corresponder por hash a um registro existente de usuário ativo, dentro do prazo de **1 hora** (`RN-AUTH-05`) e ainda não utilizado nem invalidado, sendo consumido de forma atômica. Token ausente, desconhecido, expirado, invalidado, já utilizado ou associado a conta inativa MUST resultar em `400` ProblemDetails com o código único `Identity.Auth.InvalidPasswordResetToken`. Em caso de sucesso, o sistema SHALL atualizar o hash Argon2id da senha, zerar contadores e eventual bloqueio temporário de falhas de login, **revogar imediatamente todas as sessões ativas e refresh tokens do usuário** (`RN-AUTH-07`), registrar o evento `PasswordResetCompleted` (e `SessionsRevoked` quando houver sessões encerradas) e responder `204 No Content`, exigindo login explícito com a nova credencial.

#### Scenario: Redefinição válida atualiza senha e corta todas as sessões ativas

- **WHEN** o usuário envia um token válido dentro de 1 hora e uma nova senha que atende à política forte
- **THEN** o sistema responde `204 No Content`, invalida a senha antiga e passa a aceitar apenas a nova senha (preservando eventuais espaços simples)
- **AND** todas as sessões ativas anteriores do usuário são revogadas na hora, fazendo seus access tokens e refresh tokens receberem `401` imediatamente

#### Scenario: Token expirado após 1 hora é rejeitado

- **WHEN** o usuário envia um token emitido há mais de 1 hora
- **THEN** o sistema responde `400` com o código `Identity.Auth.InvalidPasswordResetToken` e mantém a senha atual inalterada

#### Scenario: Reutilização ou submissão concorrente do mesmo token aceita no máximo uma operação

- **WHEN** um mesmo token válido é submetido em duas requisições concorrentes ou reutilizado após ter concluído a troca
- **THEN** apenas a primeira operação bem-sucedida efetiva a troca e a outra recebe `400` com `Identity.Auth.InvalidPasswordResetToken`

#### Scenario: Nova senha fora da política forte não consome o token

- **WHEN** o usuário envia um token válido acompanhado de uma nova senha que viola `RN-AUTH-02`
- **THEN** o sistema responde `400` listando os códigos `Identity.Password.*` violados e o token permanece utilizável dentro de sua validade restante

#### Scenario: Segredos de recuperação nunca são expostos em logs, eventos ou respostas

- **WHEN** ocorrem solicitações ou conclusões de redefinição de senha (com sucesso ou erro)
- **THEN** nenhum log, resposta HTTP ou registro em `identity.security_events` contém o token bruto, seu hash ou a nova senha
