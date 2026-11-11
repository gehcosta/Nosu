---
name: new-adr
description: >-
  Use this skill when making or changing a significant architectural, technology, or cross-cutting design decision in the Nōsu project.
---

# New Architecture Decision Record (`new-adr`)

Use este procedimento sempre que tomar ou alterar uma decisão arquitetural relevante.

## Passos

1. **Verifique ADRs existentes**
   - Leia `docs/architecture/adr/README.md` para descobrir o próximo número sequencial (`NNNN`) e verificar se algum ADR existente será substituído.

2. **Crie o arquivo do ADR**
   - Copie `docs/architecture/adr/0000-template.md` para `docs/architecture/adr/NNNN-<slug-em-kebab-case>.md`.
   - Escreva em **pt-BR**: contexto, decisão direta, alternativas consideradas e consequências (positivas e negativas).

3. **Atualize o índice**
   - Adicione o novo ADR na tabela de `docs/architecture/adr/README.md`.
   - Se substituir um ADR anterior, mude o status do antigo para `Substituído por ADR-NNNN`.

4. **Commit semântico**
   - `docs(kb): add adr-NNNN <short title in english>`
