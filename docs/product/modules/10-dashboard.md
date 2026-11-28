# 10 — Dashboard (`DASH`)

| Item            | Valor                                                          |
| --------------- | -------------------------------------------------------------- |
| Fase            | 1 (inicial) e evolui a cada fase                               |
| Módulo back-end | `Dashboard` (somente leitura, compõe dados dos demais módulos) |
| Status          | Proposto                                                       |

## Objetivo

Apresentar na página inicial uma visão resumida e acionável da situação atual da residência.

## Requisitos funcionais

| Código  | Bloco                                                                      | Fase           |
| ------- | -------------------------------------------------------------------------- | -------------- |
| DASH-01 | Saudação e identificação do usuário e da residência.                       | 1              |
| DASH-02 | Resumo das tarefas pendentes (minhas e da casa), com atalho para concluir. | 1              |
| DASH-03 | Últimas atividades dos moradores.                                          | 1              |
| DASH-04 | Resumo financeiro do mês.                                                  | 2              |
| DASH-05 | Despesas próximas do vencimento.                                           | 2              |
| DASH-06 | Próximos compromissos.                                                     | 3              |
| DASH-07 | Avisos e pendências importantes.                                           | 1 (avisos) / 3 |
| DASH-08 | Lista de compras atualizada.                                               | 3              |
| DASH-09 | Progresso das metas coletivas.                                             | 4              |

## Regras de negócio

- **RN-DASH-01** — Blocos de módulos desabilitados na residência não são exibidos.
- **RN-DASH-02** — O dashboard respeita a privacidade: dados financeiros pessoais aparecem apenas para o dono.
- **RN-DASH-03** — Cada bloco carrega de forma independente (falha em um não derruba os outros).

## Decisão técnica inicial

Na Fase 1 o dashboard é composto por um endpoint agregador `GET /api/v1/households/{id}/dashboard` que consulta as APIs públicas (Contracts) dos módulos. Ver `architecture/backend.md`.

## Detalhamento

_A preencher ao iniciar `feat/dashboard-initial`._
