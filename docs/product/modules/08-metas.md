# 08 — Metas e objetivos (`GOAL`)

| Item            | Valor    |
| --------------- | -------- |
| Fase            | 4        |
| Módulo back-end | `Goals`  |
| Status          | Proposto |

## Objetivo

Permitir que moradores definam e acompanhem metas financeiras e de melhoria da residência, individuais ou coletivas.

## Escopo

**Inclui:** metas financeiras, objetivos de melhoria, metas individuais e coletivas, progresso, prazos, responsáveis, marcos.

## Entidades principais

`Goal` (`GoalType`, `GoalScope`), `GoalProgress`, `Milestone`, `Contribution`.

## Requisitos funcionais

| Código  | Requisito                                                                                |
| ------- | ---------------------------------------------------------------------------------------- |
| GOAL-01 | Criar meta financeira com valor-alvo e prazo (ex.: "Reserva para sofá novo — R$ 3.000"). |
| GOAL-02 | Criar objetivo de melhoria da residência com prazo (ex.: "Pintar a sala").               |
| GOAL-03 | Definir a meta como individual ou coletiva.                                              |
| GOAL-04 | Registrar contribuições/progresso e acompanhar o percentual atingido.                    |
| GOAL-05 | Definir responsáveis e marcos intermediários.                                            |
| GOAL-06 | Exibir progresso das metas coletivas no dashboard.                                       |
| GOAL-07 | Encerrar meta como atingida, cancelada ou expirada.                                      |

## Regras de negócio

- **RN-GOAL-01** — Metas individuais financeiras são privadas ao dono, salvo se compartilhadas explicitamente.
- **RN-GOAL-02** — Contribuições em metas financeiras coletivas podem ser vinculadas a lançamentos do escopo da casa.
- **RN-GOAL-03** — Meta com prazo vencido e não atingida passa a **expirada**, podendo ser prorrogada.

## Detalhamento

_A preencher no início da Fase 4._
