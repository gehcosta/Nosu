# ADR-0001 — Registrar decisões arquiteturais

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

O projeto será desenvolvido de forma incremental, com apoio intenso de agentes de IA. Sem registro, decisões são esquecidas, rediscutidas ou contrariadas por novas implementações.

## Decisão

Registrar decisões arquiteturais relevantes como ADRs em `docs/architecture/adr/`, no formato do template `0000-template.md`, versionados junto ao código.

## Consequências

- Agentes e pessoas têm uma fonte única para entender "por que é assim".
- Toda mudança de decisão exige um novo ADR que substitui o anterior.

