# 02 — Perfis e permissões

## Estrutura

- Um **usuário** tem uma conta e um perfil.
- Uma **residência** possui vários **membros**.
- O vínculo usuário ↔ residência é a **associação** (`Membership`), que carrega o **papel**.
- Cada residência tem seus próprios dados, tarefas e configurações.
- Dados de uma residência **não podem** ser acessados por membros de outra.

## Papéis de plataforma (`RoleScope.Platform` — módulo `Identity`)

Antes do contexto de residência, cada conta possui papéis globais de plataforma gerenciados no schema `identity` e avaliados no servidor a cada requisição (fora do JWT — ADR-0010):

| Papel                       | Código                | Resumo                                                                                                                                                    |
| --------------------------- | --------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Usuário                     | `User`                | Papel atribuído automaticamente no cadastro público; libera acesso aos módulos padrão do app.                                                             |
| Administrador da plataforma | `SystemAdministrator` | Todas as permissões de `User` + gestão/auditoria global (`identity.*`); concedido apenas via SQL (`apps/api/scripts/sql/grant-system-administrator.sql`). |

## Papéis iniciais de residência (`RoleScope.Household`)

| Papel         | Código          | Resumo                                                                       |
| ------------- | --------------- | ---------------------------------------------------------------------------- |
| Administrador | `Administrator` | Gerencia residência, membros e configurações, além de tudo que o membro faz. |
| Membro        | `Member`        | Participa das tarefas e administra os módulos autorizados.                   |

## Matriz de permissões (base)

Legenda: ✅ permitido · 👤 somente o próprio registro · ⚙️ configurável pela residência · — não permitido

| Ação                                            | Administrador |   Membro    |
| ----------------------------------------------- | :-----------: | :---------: |
| Editar dados e configurações da residência      |      ✅       |      —      |
| Excluir/arquivar residência                     |      ✅       |      —      |
| Convidar moradores                              |      ✅       |     ⚙️      |
| Remover membro                                  |      ✅       |      —      |
| Alterar papel de membro                         |      ✅       |      —      |
| Sair da residência                              |      ✅¹      |     ✅      |
| Editar o próprio perfil                         |      👤       |     👤      |
| Criar/editar/excluir tarefas                    |      ✅       |     ⚙️      |
| Concluir ocorrência atribuída a si              |      ✅       |     ✅      |
| Concluir ocorrência de outro membro             |      ✅       |     ⚙️      |
| Curtir / comentar                               |      ✅       |     ✅      |
| Editar/excluir comentário                       |      👤       |     👤      |
| Moderar (excluir) comentário de terceiros       |      ✅       |      —      |
| Lançamentos financeiros da casa                 |      ✅       |     ⚙️      |
| Lançamentos financeiros pessoais                |      👤       |     👤      |
| Agenda, compras, reclamações, metas, pendências |      ✅       | ✅ (padrão) |

¹ O último administrador só pode sair após promover outro membro (ver `RN-HOME-03`).

## Regras de autorização

- **RN-PERM-01** — Toda requisição a dados de negócio deve validar que o usuário autenticado é membro ativo da residência indicada na rota.
- **RN-PERM-02** — Permissões são avaliadas no back-end. O front-end apenas oculta ações não permitidas (nunca é a única barreira).
- **RN-PERM-03** — Itens ⚙️ são ativados/desativados pelo administrador nas configurações da residência. Padrão inicial: **permitido** para membros (exceto convites, que é **permitido** e pode ser restringido).
- **RN-PERM-04** — Dados financeiros **pessoais** são visíveis apenas ao seu dono, mesmo para administradores.

## Evolução prevista

- Papéis adicionais (ex.: `Guest` — visitante temporário; `Dependent` — menor de idade com acesso restrito).
- Permissões granulares por módulo.

## Questões em aberto

- Membros podem convidar por padrão? (proposta atual: sim, desativável)
- Haverá papel "Dependente" (crianças) já na Fase 1? (proposta: não)
