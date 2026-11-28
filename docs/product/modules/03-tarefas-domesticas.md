# 03 — Tarefas domésticas (`TASK`)

| Item            | Valor    |
| --------------- | -------- |
| Fase            | 1 (MVP)  |
| Módulo back-end | `Chores` |
| Status          | Proposto |

## Objetivo

Distribuir e acompanhar as tarefas de limpeza e manutenção da casa, tornando visível e **reconhecido** o esforço de cada morador. É o coração do MVP e o recurso que dá personalidade ao Nōsu.

## Escopo

**Inclui:** cadastro de tarefas, responsáveis, divisão por morador, recorrência (única, diária, semanal, mensal), datas de início e conclusão, histórico, **curtidas e comentários**.
**Não inclui (por ora):** rodízio automático avançado, pontuação/gamificação (Fase 4), anexos de foto (avaliar Fase 3).

## Modelo conceitual

```mermaid
classDiagram
    class Chore {
      Title
      Description
      Category
      RecurrenceRule
      StartDate
      EndDate?
      DefaultAssignees
    }
    class ChoreOccurrence {
      DueDate
      Assignee
      Status
      CompletedAt?
      CompletedBy?
    }
    class ChoreLike {
      Member
      CreatedAt
    }
    class ChoreComment {
      Author
      Content
      CreatedAt
      EditedAt?
    }
    Chore "1" --> "*" ChoreOccurrence : gera
    ChoreOccurrence "1" --> "*" ChoreLike
    ChoreOccurrence "1" --> "*" ChoreComment
```

- **Tarefa (`Chore`)** é a definição (o "quê" e "com que frequência").
- **Ocorrência (`ChoreOccurrence`)** é a instância em uma data (o "quando" e "quem"). Conclusão, curtidas e comentários acontecem na ocorrência.

## Requisitos funcionais — gestão de tarefas

| Código  | Requisito                                                                           | Fase |
| ------- | ----------------------------------------------------------------------------------- | ---- |
| TASK-10 | Um membro autorizado pode criar uma tarefa com título, descrição e categoria.       | 1    |
| TASK-11 | A tarefa pode ter um ou mais responsáveis.                                          | 1    |
| TASK-12 | A tarefa pode ser única ou recorrente (diária, semanal com dias da semana, mensal). | 1    |
| TASK-13 | A tarefa tem data de início e, opcionalmente, data de término da recorrência.       | 1    |
| TASK-14 | O sistema gera as ocorrências conforme a recorrência.                               | 1    |
| TASK-15 | O responsável pode iniciar, concluir ou pular uma ocorrência.                       | 1    |
| TASK-16 | O membro pode ver as tarefas por dia/semana, por responsável e por status.          | 1    |
| TASK-17 | O membro pode ver o histórico de ocorrências concluídas.                            | 1    |
| TASK-18 | Um membro autorizado pode editar ou excluir uma tarefa.                             | 1    |
| TASK-19 | Uma ocorrência pode ser reatribuída a outro membro.                                 | 1    |
| TASK-20 | Rodízio automático de responsáveis entre ocorrências.                               | 3    |
| TASK-21 | Anexar foto ao concluir a tarefa.                                                   | 3    |

## Requisitos funcionais — interações (recurso especial)

| Código  | Requisito                                                                            | Fase |
| ------- | ------------------------------------------------------------------------------------ | ---- |
| TASK-01 | Um membro pode curtir uma ocorrência concluída (ou em andamento — ver `RN-TASK-05`). | 1    |
| TASK-02 | Um membro pode remover sua própria curtida.                                          | 1    |
| TASK-03 | Um membro pode comentar em uma ocorrência.                                           | 1    |
| TASK-04 | Os comentários identificam o autor e a data.                                         | 1    |
| TASK-05 | O autor pode editar ou excluir seu próprio comentário.                               | 1    |
| TASK-06 | Todos os membros autorizados podem visualizar as interações.                         | 1    |
| TASK-07 | O sistema atualiza a contagem de curtidas e comentários.                             | 1    |

### Exemplo ilustrativo

> **Limpeza da cozinha** — _Concluída_
> Limpar bancada, fogão, pia e organizar os utensílios.
> Responsável: João · Concluída em 07/11/2026
> ❤️ 3 curtidas · 💬 2 comentários
> **Maria:** Ficou muito bom! Obrigada por deixar tudo organizado ❤️
> **Pedro:** Valeu! Agora está tudo em ordem.

## Regras de negócio

- **RN-TASK-01** — Toda tarefa pertence a uma residência; responsáveis devem ser membros ativos dela.
- **RN-TASK-02** — Ocorrências são geradas em uma **janela deslizante** (ex.: próximos 30 dias) para evitar volume infinito; editar a recorrência afeta apenas ocorrências **futuras não iniciadas**.
- **RN-TASK-03** — Ocorrência com data vencida e não concluída é exibida como **atrasada** (status derivado, não persistido).
- **RN-TASK-04** — Concluir registra `CompletedAt` e `CompletedBy`. Uma ocorrência concluída pode ser reaberta apenas pelo autor da conclusão ou por administrador, em até 24 h.
- **RN-TASK-05** — Curtidas são permitidas em ocorrências **em andamento** e **concluídas**, com destaque visual para as concluídas. Não é possível curtir ocorrências pendentes ou puladas. _Objetivo: estimular reconhecimento sem transformar em competição._
- **RN-TASK-06** — Cada membro pode curtir uma ocorrência **no máximo uma vez** (curtir é idempotente; descurtir remove).
- **RN-TASK-07** — O responsável pode curtir a própria ocorrência? **Não** — curtida é reconhecimento de outros.
- **RN-TASK-08** — Comentários: 1 a 1.000 caracteres; editados exibem marcação "editado". Excluídos por moderação mostram "comentário removido".
- **RN-TASK-09** — Excluir uma tarefa preserva as ocorrências já concluídas no histórico (soft delete).
- **RN-TASK-10** — Curtidas e comentários geram atividade no feed e notificação ao responsável (ver módulo 11).

## Questões em aberto

- Quem pode concluir uma ocorrência atribuída a outro membro? Proposta: administrador sempre; membros conforme configuração.
- Tamanho da janela de geração de ocorrências (30 dias?).
- Reações além de "curtir" (ex.: emojis) no futuro?

## Detalhamento

_A preencher ao iniciar `feat/chores-core` e `feat/chores-interactions`._
