# ADR-0004 — Neon Postgres com schema por módulo

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

Precisamos de um PostgreSQL gerenciado, barato no início, com bom fluxo de desenvolvimento — e sem Docker no ambiente local.

## Decisão

- Usar **Neon Postgres** (região AWS São Paulo).
- Um banco, **um schema por módulo**, um `DbContext` por módulo.
- Usar **branches do Neon**: `main` (produção), `dev` (desenvolvimento/testes locais) e `preview/pr-<n>` (efêmero por PR).

## Consequências

- Ambientes isolados por PR sem custo de infraestrutura extra e sem Docker.
- Dependência de rede para desenvolver e testar integração (aceita).
- Portável: é Postgres padrão; migração para RDS/VPS não muda o código.

