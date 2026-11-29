---
name: new-feature
description: >-
  Use this skill when starting any new implementation, feature, fix, refactoring, or documentation task in the Nōsu repository. Guides branch creation (feat/<slug>), module documentation refinement, implementation, testing, and semantic commits.
---

# New Feature Workflow (`new-feature`)

Execute este fluxo sempre que iniciar uma nova entrega no Nōsu.

## Passos

1. **Identifique o módulo e os requisitos**
   - Leia `AGENTS.md` e o documento do módulo correspondente em `docs/product/modules/`.
   - Liste os códigos de requisito (`XXX-nn`) e regras de negócio (`RN-XXX-nn`) envolvidos.
   - Consulte `docs/product/01-glossario.md` para usar os termos exatos em inglês no código e em pt-BR na documentação/UI.

2. **Crie a branch a partir da `main` atualizada**
   - Apenas branches `feat/<slug-em-kebab-case>` são permitidas (ver `docs/engineering/git-workflow.md`).
   - Execute:
     ```powershell
     git switch main
     git pull --ff-only
     git switch -c feat/<slug>
     node scripts/check-branch-name.mjs
     ```

3. **Refine a documentação antes do código (se aplicável)**
   - Se a implementação inaugura ou aprofunda um módulo, preencha a seção `## Detalhamento` do arquivo em `docs/product/modules/` com critérios de aceite, endpoints e fluxos.
   - Se houver dúvida de produto nas "Questões em aberto", **pergunte ao usuário** antes de assumir.
   - Faça um commit dedicado para a documentação:
     `docs(kb): refine <module> requirements for <feature>`

4. **Implemente seguindo a arquitetura**
   - Documentação de bibliotecas: acione a skill `context7-docs` (servidor MCP Context7) ao trabalhar com APIs sensíveis a versão (`.NET 10`, `EF Core 10`, `Mediator 3`, `Expo SDK 58`, `React 19`, `Zod v4`, `TanStack Query v5`, etc.).
   - Back-end (`apps/api`): respeite `apps/api/AGENTS.md` e `docs/architecture/backend.md` (Domain → Application → Infrastructure/Presentation, isolamento por `HouseholdId`, Result pattern).
   - Front-end (`apps/app`): respeite `apps/app/AGENTS.md` e `docs/architecture/frontend.md` (Expo Router, `packages/api-client`, TanStack Query, i18n pt-BR).

5. **Adicione e execute os testes**
   - Toda regra `RN-*` implementada deve ter teste unitário.
   - Endpoints de negócio devem ter teste de isolamento entre residências (acesso cruzado → 404).

6. **Faça commits semânticos pequenos e em inglês**
   - Formato: `<type>(<scope>): <subject>` (minúsculas, imperativo, ≤ 100 caracteres).
   - Exemplo: `feat(chores): add like endpoint for completed occurrences`
