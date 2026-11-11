# ADR-0009 — Monorepo e convenções Git

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

Queremos que pessoas e IA enxerguem o sistema como um todo (front, back, contrato e documentação) e que o histórico seja legível e padronizado.

## Decisão

- **Monorepo** no GitHub: `apps/api` (.NET), `apps/app` (Expo), `packages/*` (TS compartilhado), `docs/` (knowledge base).
- **pnpm workspaces + Turborepo** para o lado JS; solução `.slnx` para o .NET.
- **Branches:** somente `main` (protegida) e `feat/<slug>`; merge por PR com **squash**.
- **Commits:** Conventional Commits **em inglês**, validados por commitlint via **Lefthook**.
- **Documentação** em pt-BR; código em inglês; glossário como ponte.

## Consequências

- Mudanças de contrato front/back no mesmo PR.
- Uma única fonte de contexto para agentes de IA (`AGENTS.md` + `docs/`).
- Hooks e CI garantem padrão de branch e commit.

