---
name: refine-module
description: >-
  Use this skill before coding a module or feature to expand its generalist scope in docs/product/modules/*.md into detailed acceptance criteria, domain model, API endpoints, and UI flows.
---

# Refine Module Scope (`refine-module`)

Os documentos em `docs/product/modules/*.md` começam com escopo generalista. Antes de implementar requisitos de um módulo, aprofunde a seção `## Detalhamento`.

## Passos

1. **Leia o contexto**
   - Leia o arquivo do módulo em `docs/product/modules/`.
   - Leia `docs/product/01-glossario.md` e `docs/product/02-perfis-e-permissoes.md`.

2. **Resolva questões em aberto**
   - Verifique a seção `## Questões em aberto` do módulo.
   - Se alguma questão impactar os requisitos que serão implementados, **pergunte ao usuário** e registre a decisão nas regras de negócio (`RN-XXX-nn`).

3. **Preencha a seção `## Detalhamento`**
   Inclua para os requisitos do ciclo atual:
   - **Critérios de aceite** (Dado / Quando / Então) referenciando `XXX-nn` e `RN-XXX-nn`.
   - **Modelo de domínio**: agregados, entidades, value objects e eventos de domínio (nomes do glossário).
   - **Contrato de API**: rotas (`/api/v1/households/{householdId}/...`), payloads e códigos HTTP.
   - **Telas e estados da UI**: vazio, carregando, erro e sucesso.
   - Atualize o status dos requisitos refinados na tabela.

4. **Atualize o glossário**
   - Se surgirem novos termos do domínio, adicione-os em `docs/product/01-glossario.md`.

5. **Commit semântico**
   - `docs(kb): refine <module> specification for <feature>`
