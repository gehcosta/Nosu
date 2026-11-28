# 04 — Financeiro doméstico (`FIN`)

| Item            | Valor     |
| --------------- | --------- |
| Fase            | 2         |
| Módulo back-end | `Finance` |
| Status          | Proposto  |

## Objetivo

Dar transparência às finanças da casa: receitas, despesas compartilhadas e individuais, contas fixas, divisão entre moradores, vencimentos e visão mensal.

## Escopo

**Inclui:** receitas e despesas, escopo da casa × pessoal, despesas fixas/recorrentes, categorias, divisão de contas, controle de pagamentos e vencimentos, acerto de contas entre moradores, calculadora financeira (simulações), resumo mensal e histórico.
**Não inclui:** integração bancária/Open Finance, pagamentos dentro do app, emissão de boletos.

## Entidades principais

`Transaction` (`Income`/`Expense`), `FinancialScope`, `Category`, `RecurringExpense`, `ExpenseShare`, `Payment`, `Settlement`, `MonthlySummary`.

## Requisitos funcionais

| Código | Requisito                                                                                            |
| ------ | ---------------------------------------------------------------------------------------------------- |
| FIN-01 | Registrar receitas e despesas com valor, data, categoria e descrição.                                |
| FIN-02 | Classificar o lançamento como **da casa** (compartilhado) ou **pessoal** (individual).               |
| FIN-03 | Cadastrar despesas fixas/recorrentes que geram lançamentos automaticamente.                          |
| FIN-04 | Dividir uma despesa da casa entre membros: igualmente, por percentual ou por valor.                  |
| FIN-05 | Registrar quem pagou a despesa e os pagamentos de cada parte.                                        |
| FIN-06 | Controlar vencimentos com status: a vencer, vencida, paga.                                           |
| FIN-07 | Mostrar saldo entre membros (quem deve a quem) e registrar acertos.                                  |
| FIN-08 | Calculadora financeira para simulações (ex.: divisão de nova conta, meta de economia, parcelamento). |
| FIN-09 | Resumo mensal: receitas, despesas por categoria, saldo, comparação com meses anteriores.             |
| FIN-10 | Histórico financeiro com filtros por período, categoria, escopo e membro.                            |
| FIN-11 | Gerenciar categorias da residência (padrões + personalizadas).                                       |

## Regras de negócio

- **RN-FIN-01** — **Despesas da casa e pessoais nunca se misturam**: relatórios, saldos e divisões da residência consideram apenas o escopo `Household`.
- **RN-FIN-02** — Lançamentos pessoais são visíveis **somente ao dono** (ver `RN-PERM-04`).
- **RN-FIN-03** — A soma das partes de uma divisão deve ser exatamente igual ao valor total; diferenças de arredondamento (centavos) vão para o pagador.
- **RN-FIN-04** — Valores monetários em `numeric(18,2)` com moeda da residência; sem ponto flutuante.
- **RN-FIN-05** — Alterar uma despesa recorrente afeta apenas lançamentos futuros.
- **RN-FIN-06** — Lançamentos com pagamento registrado não podem ser excluídos, apenas estornados (preserva histórico).
- **RN-FIN-07** — Despesas próximas do vencimento (padrão: 3 dias) geram notificação aos responsáveis.

## Questões em aberto

- Suporte a múltiplas moedas por residência? Proposta: não; uma moeda por residência.
- Receitas da casa fazem sentido (ex.: aluguel de vaga) ou receitas são só pessoais?

## Detalhamento

_A preencher no início da Fase 2._
