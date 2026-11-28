# 06 — Lista de compras (`SHOP`)

| Item            | Valor      |
| --------------- | ---------- |
| Fase            | 3          |
| Módulo back-end | `Shopping` |
| Status          | Proposto   |

## Objetivo

Manter listas de compras compartilhadas e sempre atualizadas, sabendo quem pediu e quem comprou.

## Escopo

**Inclui:** listas compartilhadas, inclusão/remoção de itens, marcação de comprado, autoria, categorias, histórico.
**Não inclui (por ora):** comparação de preços, integração com mercados.

## Entidades principais

`ShoppingList`, `ShoppingItem`, `Category`, `PurchaseHistory`.

## Requisitos funcionais

| Código  | Requisito                                                                |
| ------- | ------------------------------------------------------------------------ |
| SHOP-01 | Criar listas compartilhadas (ex.: "Mercado", "Farmácia").                |
| SHOP-02 | Incluir itens com nome, quantidade, unidade e observação.                |
| SHOP-03 | Remover itens.                                                           |
| SHOP-04 | Marcar/desmarcar item como comprado.                                     |
| SHOP-05 | Identificar quem adicionou e quem comprou cada item.                     |
| SHOP-06 | Organizar itens por categoria (hortifrúti, limpeza, higiene…).           |
| SHOP-07 | Consultar o histórico de compras e readicionar itens frequentes.         |
| SHOP-08 | Registrar o valor da compra e opcionalmente gerar despesa no financeiro. |

## Regras de negócio

- **RN-SHOP-01** — Itens comprados saem da lista ativa e vão para o histórico ao "finalizar compra" (ou após 24 h).
- **RN-SHOP-02** — Adicionar um item já existente e não comprado incrementa a quantidade em vez de duplicar (com confirmação).
- **RN-SHOP-03** — Gerar despesa a partir da compra (SHOP-08) cria um lançamento no escopo da casa, integrando via evento ao módulo Financeiro.

## Questões em aberto

- Uso no mercado com conexão ruim exige modo offline já na Fase 3?

## Detalhamento

_A preencher no início da Fase 3._
