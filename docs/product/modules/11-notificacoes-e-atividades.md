# 11 — Notificações e atividades (`NOTIF` / `ACT`)

| Item             | Valor                                         |
| ---------------- | --------------------------------------------- |
| Fase             | Transversal — base na Fase 1, evolui em todas |
| Módulos back-end | `Notifications`, `Activity`                   |
| Status           | Proposto                                      |

## Objetivo

- **Atividades:** registrar o que acontece de relevante na residência (feed e histórico de participação).
- **Notificações:** avisar as pessoas certas, no canal certo, sem excesso.

Ambos são alimentados por **eventos de integração** publicados pelos demais módulos (ex.: `ChoreOccurrenceCompleted`, `ChoreCommentAdded`).

## Requisitos funcionais — atividades

| Código | Requisito                                                                     | Fase |
| ------ | ----------------------------------------------------------------------------- | ---- |
| ACT-01 | Registrar atividades relevantes (tarefa concluída, comentário, novo membro…). | 1    |
| ACT-02 | Exibir feed cronológico das atividades da residência.                         | 1    |
| ACT-03 | Cada atividade identifica autor, ação, alvo e data, com link para o item.     | 1    |
| ACT-04 | Histórico de participação por membro (relatórios).                            | 4    |

## Requisitos funcionais — notificações

| Código   | Requisito                                                                        | Fase  |
| -------- | -------------------------------------------------------------------------------- | ----- |
| NOTIF-01 | Notificações in-app com contador de não lidas.                                   | 1     |
| NOTIF-02 | Marcar notificações como lidas (individual e todas).                             | 1     |
| NOTIF-03 | Notificar: tarefa atribuída, curtida/comentário na minha tarefa, convite aceito. | 1     |
| NOTIF-04 | Notificações por e-mail (resumo e eventos críticos).                             | 3     |
| NOTIF-05 | Push na web (PWA) e nativo (Expo Notifications/FCM/APNs).                        | 3 / 5 |
| NOTIF-06 | Preferências por tipo de notificação e canal; horário de silêncio.               | 3     |
| NOTIF-07 | Notificações de vencimentos financeiros e lembretes.                             | 2 / 3 |
| NOTIF-08 | Notificações inteligentes (agrupamento, melhor horário).                         | 4     |

## Regras de negócio

- **RN-NOTIF-01** — O autor de uma ação não recebe notificação da própria ação.
- **RN-NOTIF-02** — Múltiplas curtidas em curto intervalo são agrupadas ("Maria e mais 2 curtiram…").
- **RN-NOTIF-03** — Notificações in-app são mantidas por 90 dias.
- **RN-ACT-01** — Atividades são imutáveis; refletem o momento em que ocorreram.
- **RN-ACT-02** — Atividades de itens privados (ex.: financeiro pessoal) não entram no feed da residência.

## Detalhamento

_A preencher ao iniciar `feat/activity-feed` e `feat/notifications-in-app`._
