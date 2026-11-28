# 07 — Reclamações e melhorias (`ISS`)

| Item            | Valor    |
| --------------- | -------- |
| Fase            | 3        |
| Módulo back-end | `Issues` |
| Status          | Proposto |

## Objetivo

Dar um canal organizado e respeitoso para registrar problemas da casa e sugerir melhorias, acompanhando até a resolução.

## Escopo

**Inclui:** registro de problemas e sugestões, comentários, prioridade, status, responsáveis.
**Não inclui (por ora):** registros anônimos (avaliar), orçamentos de prestadores.

## Entidades principais

`Issue` (`IssueType`, `Priority`, `IssueStatus`), `IssueComment`.

## Requisitos funcionais

| Código | Requisito                                                                           |
| ------ | ----------------------------------------------------------------------------------- |
| ISS-01 | Registrar um problema encontrado na casa (título, descrição, local, foto opcional). |
| ISS-02 | Registrar uma sugestão de melhoria.                                                 |
| ISS-03 | Comentar em um registro.                                                            |
| ISS-04 | Classificar por prioridade: baixa, média, alta, urgente.                            |
| ISS-05 | Atualizar status: aberto → em análise → em andamento → resolvido.                   |
| ISS-06 | Atribuir um ou mais responsáveis.                                                   |
| ISS-07 | Filtrar por tipo, status, prioridade e responsável.                                 |
| ISS-08 | Converter uma melhoria em meta ou um problema em tarefa.                            |

## Regras de negócio

- **RN-ISS-01** — Todo registro inicia com status **aberto**.
- **RN-ISS-02** — Somente autor, responsáveis ou administrador alteram status e prioridade.
- **RN-ISS-03** — Ao marcar como **resolvido**, é obrigatório um comentário de resolução; o autor pode reabrir em até 7 dias.
- **RN-ISS-04** — Mudanças de status notificam autor e responsáveis.

## Questões em aberto

- Permitir registros anônimos para reduzir atrito na convivência?

## Detalhamento

_A preencher no início da Fase 3._
