# 05 — Agenda compartilhada (`AGD`)

| Item            | Valor      |
| --------------- | ---------- |
| Fase            | 3          |
| Módulo back-end | `Calendar` |
| Status          | Proposto   |

## Objetivo

Reunir os compromissos da casa e dos moradores em uma agenda única, reduzindo conflitos e esquecimentos.

## Escopo

**Inclui:** eventos individuais e coletivos, datas importantes recorrentes, visualizações diária/semanal/mensal, lembretes.
**Não inclui (por ora):** sincronização com Google Calendar/Apple Calendar (avaliar Fase 4).

## Entidades principais

`CalendarEvent`, `Attendee`, `ImportantDate`, `EventReminder`.

## Requisitos funcionais

| Código | Requisito                                                                                                   |
| ------ | ----------------------------------------------------------------------------------------------------------- |
| AGD-01 | Criar evento com título, descrição, local, início, fim (ou dia inteiro).                                    |
| AGD-02 | Definir o evento como individual (visível a todos, com um participante) ou coletivo (vários participantes). |
| AGD-03 | Cadastrar datas importantes com repetição anual.                                                            |
| AGD-04 | Visualizar a agenda por dia, semana e mês.                                                                  |
| AGD-05 | Configurar lembretes antes do evento (ex.: 15 min, 1 h, 1 dia).                                             |
| AGD-06 | Editar/excluir eventos; eventos recorrentes permitem alterar uma ocorrência ou todas as futuras.            |
| AGD-07 | Exibir na agenda os vencimentos financeiros e tarefas (camadas opcionais).                                  |
| AGD-08 | Exportar evento em formato iCalendar (.ics).                                                                |

## Regras de negócio

- **RN-AGD-01** — Horários são armazenados em UTC e exibidos no fuso da residência.
- **RN-AGD-02** — Somente o criador ou um administrador pode editar/excluir um evento coletivo.
- **RN-AGD-03** — Evento marcado como **privado** exibe apenas "ocupado" para os demais membros.

## Questões em aberto

- Participantes precisam confirmar presença?

## Detalhamento

_A preencher no início da Fase 3._
