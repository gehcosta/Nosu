# 01 — Identidade e acesso (`AUTH`)

| Item            | Valor      |
| --------------- | ---------- |
| Fase            | 1 (MVP)    |
| Módulo back-end | `Identity` |
| Status          | Proposto   |

## Objetivo

Permitir que pessoas criem conta, autentiquem-se com segurança e gerenciem seu perfil, servindo de base para todos os demais módulos.

## Escopo

**Inclui:** cadastro com e-mail e senha, confirmação de e-mail, login, logout, renovação de sessão, recuperação de senha, perfil (nome de exibição, foto), exclusão de conta (LGPD).
**Não inclui (por ora):** login social (Google/Apple), autenticação em dois fatores, SSO.

## Entidades principais

`User`, `UserProfile`, `RefreshToken`, `EmailConfirmationToken`, `PasswordResetToken`.

## Requisitos funcionais

| Código  | Requisito                                                                          | Fase |
| ------- | ---------------------------------------------------------------------------------- | ---- |
| AUTH-01 | O visitante pode se cadastrar com nome, e-mail e senha.                            | 1    |
| AUTH-02 | O sistema envia e-mail de confirmação; contas não confirmadas têm acesso limitado. | 1    |
| AUTH-03 | O usuário pode fazer login com e-mail e senha.                                     | 1    |
| AUTH-04 | A sessão é mantida por refresh token e renovada sem novo login enquanto válida.    | 1    |
| AUTH-05 | O usuário pode encerrar a sessão (logout), invalidando o refresh token.            | 1    |
| AUTH-06 | O usuário pode solicitar redefinição de senha por e-mail.                          | 1    |
| AUTH-07 | O usuário pode redefinir a senha por link de uso único e com validade.             | 1    |
| AUTH-08 | O usuário pode visualizar e editar seu perfil (nome de exibição, foto).            | 1    |
| AUTH-09 | O usuário pode alterar a senha estando logado.                                     | 1    |
| AUTH-10 | O usuário pode excluir sua conta e solicitar exportação de dados (LGPD).           | 2    |
| AUTH-11 | Login social com Google e Apple.                                                   | 5    |

## Regras de negócio

- **RN-AUTH-01** — O e-mail é único no sistema (comparação sem diferenciar maiúsculas/minúsculas).
- **RN-AUTH-02** — Senha com no mínimo 8 caracteres, contendo letras e números; não pode estar em lista de senhas vazadas comuns.
- **RN-AUTH-03** — Após 5 tentativas de login falhas em 15 minutos, a conta é temporariamente bloqueada por 15 minutos.
- **RN-AUTH-04** — Access token expira em 15 minutos; refresh token em 30 dias, **rotativo** (cada uso gera um novo e invalida o anterior). Reuso de token invalidado revoga toda a família de tokens.
- **RN-AUTH-05** — Links de confirmação e redefinição são de uso único; validade de 24 h (confirmação) e 1 h (redefinição).
- **RN-AUTH-06** — A resposta de "esqueci minha senha" é sempre a mesma, exista ou não o e-mail (evita enumeração de contas).
- **RN-AUTH-07** — Redefinir a senha revoga todas as sessões ativas.
- **RN-AUTH-08** — A exclusão de conta anonimiza o autor em registros compartilhados (comentários, tarefas) em vez de apagá-los, preservando o histórico da residência.

## Questões em aberto

- Exigir confirmação de e-mail antes de criar/entrar em uma residência?
- Provedor de e-mail transacional: Resend (proposta) ou SendGrid?

## Detalhamento

_A preencher ao iniciar `feat/identity-auth`: fluxos, critérios de aceite, endpoints, telas._
