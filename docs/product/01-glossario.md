# 01 — Glossário

Linguagem ubíqua do Nōsu. **Documentação e UI usam o termo em pt-BR; código usa o termo em inglês.** Não crie sinônimos: se um termo novo surgir, adicione-o aqui no mesmo PR.

## Núcleo

| pt-BR (docs/UI)             | Código (inglês)         | Definição                                                                          |
| --------------------------- | ----------------------- | ---------------------------------------------------------------------------------- |
| Usuário                     | `User`                  | Pessoa com conta no Nōsu (credenciais e perfil).                                   |
| Perfil                      | `UserProfile`           | Dados públicos do usuário dentro do app: nome de exibição, foto.                   |
| Sessão                      | `UserSession`           | Sessão autenticada de um navegador/dispositivo; família de refresh tokens.         |
| Token de renovação          | `RefreshToken`          | Token opaco rotativo armazenado apenas como hash para renovar uma sessão.          |
| Token de redefinição        | `PasswordResetToken`    | Token opaco de uso único (validade de 1 h) armazenado como hash para trocar senha. |
| Papel de plataforma         | `Role` / `RoleScope`    | Papel catalogado no módulo `Identity` com escopo `Platform` ou `Household`.        |
| Permissão                   | `Permission`            | Capacidade granular verificada no servidor (`<modulo>.<recurso>.<acao>`).          |
| Item de menu                | `MenuItem`              | Entrada de navegação hierárquica filtrada por permissão e chave i18n.              |
| Evento de segurança         | `SecurityEvent`         | Registro imutável de auditoria de autenticação e controle de acesso.               |
| Residência                  | `Household`             | Casa compartilhada. Unidade de isolamento de dados (tenant).                       |
| Morador / Membro            | `Member` / `Membership` | Vínculo de um usuário com uma residência, com um papel.                            |
| Papel                       | `HouseholdRole`         | Nível de acesso na residência: `Administrator` ou `Member`.                        |
| Administrador               | `Administrator`         | Membro que gerencia residência, membros e configurações.                           |
| Convite                     | `Invitation`            | Pedido para um usuário entrar em uma residência; tem código/link e validade.       |
| Configurações da residência | `HouseholdSettings`     | Preferências: fuso horário, moeda, módulos habilitados.                            |

## Tarefas domésticas

| pt-BR                | Código                     | Definição                                                                                                                        |
| -------------------- | -------------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| Tarefa               | `Chore`                    | Definição de uma atividade de limpeza/manutenção (título, descrição, recorrência, responsáveis).                                 |
| Ocorrência da tarefa | `ChoreOccurrence`          | Instância concreta de uma tarefa em uma data, com responsável e status. É nela que acontecem conclusão, curtidas e comentários.  |
| Recorrência          | `RecurrenceRule`           | Regra de repetição: única, diária, semanal ou mensal.                                                                            |
| Responsável          | `Assignee`                 | Membro encarregado de uma ocorrência.                                                                                            |
| Rodízio              | `RotationPolicy`           | Forma de alternar responsáveis entre ocorrências (fase posterior).                                                               |
| Status da ocorrência | `ChoreStatus`              | `Pending` (pendente), `InProgress` (em andamento), `Completed` (concluída), `Skipped` (pulada), `Overdue` (atrasada — derivado). |
| Curtida              | `Like` / `ChoreLike`       | Reconhecimento de um membro em uma ocorrência.                                                                                   |
| Comentário           | `Comment` / `ChoreComment` | Mensagem de um membro em uma ocorrência.                                                                                         |
| Histórico de tarefas | `ChoreHistory`             | Ocorrências concluídas/puladas ao longo do tempo.                                                                                |

## Financeiro

| pt-BR                     | Código                   | Definição                                                                          |
| ------------------------- | ------------------------ | ---------------------------------------------------------------------------------- |
| Lançamento                | `Transaction`            | Registro financeiro (receita ou despesa).                                          |
| Receita                   | `Income`                 | Entrada de dinheiro.                                                               |
| Despesa                   | `Expense`                | Saída de dinheiro.                                                                 |
| Escopo financeiro         | `FinancialScope`         | `Household` (da casa/compartilhada) ou `Personal` (individual). Nunca se misturam. |
| Despesa fixa / recorrente | `RecurringExpense`       | Modelo que gera despesas periodicamente (aluguel, internet).                       |
| Categoria                 | `Category`               | Classificação do lançamento (moradia, mercado, contas…).                           |
| Divisão                   | `Split` / `ExpenseShare` | Parte de uma despesa compartilhada atribuída a um membro.                          |
| Vencimento                | `DueDate`                | Data limite de pagamento.                                                          |
| Pagamento                 | `Payment`                | Registro de quitação de uma despesa ou parte dela.                                 |
| Acerto de contas          | `Settlement`             | Compensação entre membros (quem deve a quem).                                      |
| Simulação                 | `Simulation`             | Cálculo da calculadora financeira, sem persistência obrigatória.                   |
| Resumo mensal             | `MonthlySummary`         | Consolidação de receitas, despesas e saldo do mês.                                 |

## Agenda

| pt-BR                | Código          | Definição                                                    |
| -------------------- | --------------- | ------------------------------------------------------------ |
| Evento / Compromisso | `CalendarEvent` | Compromisso com data/hora, individual ou coletivo.           |
| Participante         | `Attendee`      | Membro vinculado ao evento.                                  |
| Data importante      | `ImportantDate` | Data anual recorrente (aniversário, vencimento de contrato). |
| Lembrete de evento   | `EventReminder` | Aviso antecipado de um evento.                               |

## Lista de compras

| pt-BR                | Código            | Definição                                            |
| -------------------- | ----------------- | ---------------------------------------------------- |
| Lista de compras     | `ShoppingList`    | Lista compartilhada da residência.                   |
| Item                 | `ShoppingItem`    | Produto na lista, com quantidade, categoria e autor. |
| Comprado             | `Purchased`       | Marcação de item adquirido (quem e quando).          |
| Histórico de compras | `PurchaseHistory` | Itens comprados ao longo do tempo.                   |

## Reclamações e melhorias

| pt-BR                 | Código        | Definição                                                                                         |
| --------------------- | ------------- | ------------------------------------------------------------------------------------------------- |
| Registro / Ocorrência | `Issue`       | Problema na casa ou sugestão de melhoria.                                                         |
| Tipo                  | `IssueType`   | `Problem` (reclamação) ou `Improvement` (melhoria).                                               |
| Prioridade            | `Priority`    | `Low`, `Medium`, `High`, `Urgent`.                                                                |
| Status                | `IssueStatus` | `Open` (aberto), `UnderReview` (em análise), `InProgress` (em andamento), `Resolved` (resolvido). |

## Metas

| pt-BR           | Código         | Definição                                                           |
| --------------- | -------------- | ------------------------------------------------------------------- |
| Meta / Objetivo | `Goal`         | Alvo a ser alcançado, com prazo e responsáveis.                     |
| Tipo de meta    | `GoalType`     | `Financial` (financeira) ou `Improvement` (melhoria da residência). |
| Abrangência     | `GoalScope`    | `Individual` ou `Collective`.                                       |
| Progresso       | `GoalProgress` | Percentual/valor atingido.                                          |
| Marco           | `Milestone`    | Etapa intermediária de uma meta.                                    |

## Pendências, notificações e atividades

| pt-BR              | Código         | Definição                                                      |
| ------------------ | -------------- | -------------------------------------------------------------- |
| Pendência          | `PendingItem`  | Item a resolver, com status pendente/concluído.                |
| Aviso              | `Notice`       | Comunicado importante para os moradores (mural).               |
| Lembrete           | `Reminder`     | Alerta com data e horário para um ou mais membros.             |
| Notificação        | `Notification` | Mensagem entregue a um usuário (in-app, e-mail, push).         |
| Atividade          | `Activity`     | Registro de algo relevante que aconteceu na residência (feed). |
| Feed de atividades | `ActivityFeed` | Lista cronológica das últimas atividades.                      |

## Termos técnicos

| Termo                | Significado no projeto                                                          |
| -------------------- | ------------------------------------------------------------------------------- |
| Tenant               | Uma residência. Isolamento por `HouseholdId`.                                   |
| Módulo               | Contexto delimitado do back-end (ex.: `Chores`, `Finance`).                     |
| Contracts            | Projeto público de um módulo; único ponto que outros módulos podem referenciar. |
| Evento de domínio    | Fato ocorrido dentro de um módulo (`ChoreOccurrenceCompleted`).                 |
| Evento de integração | Fato publicado para outros módulos via Outbox.                                  |
