# Fluxo Git e commits

## Branches

| Branch        | Uso                                                               | Regras                                                                           |
| ------------- | ----------------------------------------------------------------- | -------------------------------------------------------------------------------- |
| `main`        | Código estável, sempre implantável                                | Protegida no GitHub: sem push direto, PR obrigatório, CI verde, histórico linear |
| `feat/<slug>` | **Toda** implementação (feature, correção, docs, setup, refactor) | Criada a partir da `main` atualizada; vida curta                                 |

`<slug>` em kebab-case, inglês, descrevendo a entrega: `feat/chores-interactions`, `feat/identity-auth`, `feat/fix-like-counter`.

Validação: `pnpm check:branch` (também roda no `pre-push` e no CI).

## Ciclo de uma implementação

```mermaid
flowchart LR
    a["git switch main<br/>git pull"] --> b["git switch -c feat/slug"]
    b --> c["Atualiza docs do módulo<br/>(se aprofundar escopo)"]
    c --> d["Implementa + testes<br/>commits semânticos"]
    d --> e["git push -u origin feat/slug"]
    e --> f["PR → main<br/>CI + review"]
    f --> g["Squash merge<br/>apaga a branch"]
```

```powershell
git switch main; git pull
git switch -c feat/chores-interactions
# ... trabalho e commits ...
git push -u origin feat/chores-interactions
gh pr create --fill   # opcional, com GitHub CLI
```

## Commits — Conventional Commits (em inglês)

Formato:

```
<type>(<scope>): <subject>

[body opcional: o quê e por quê]

[footer opcional: BREAKING CHANGE: ..., Refs: TASK-01]
```

- `subject` em **inglês**, **minúsculas**, **imperativo**, sem ponto final, ≤ 100 caracteres no cabeçalho.
- `scope` opcional, mas recomendado (lista em `commitlint.config.mjs`): `identity`, `households`, `chores`, `finance`, `api`, `app`, `db`, `ci`, `kb`, `repo`…

| Tipo       | Quando usar                               | Exemplo                                                 |
| ---------- | ----------------------------------------- | ------------------------------------------------------- |
| `feat`     | Nova funcionalidade                       | `feat(chores): add like to chore occurrence`            |
| `fix`      | Correção de bug                           | `fix(chores): prevent duplicate likes from same member` |
| `docs`     | Documentação / knowledge base             | `docs(kb): detail chores business rules`                |
| `refactor` | Mudança interna sem alterar comportamento | `refactor(households): extract invitation policy`       |
| `test`     | Testes                                    | `test(chores): cover recurrence generation edge cases`  |
| `perf`     | Desempenho                                | `perf(dashboard): cache household summary query`        |
| `style`    | Formatação (sem lógica)                   | `style(app): apply prettier`                            |
| `build`    | Build, dependências                       | `build(deps): bump ef core to 10.0.1`                   |
| `ci`       | Pipelines                                 | `ci: add api build workflow`                            |
| `chore`    | Tarefas de manutenção                     | `chore(repo): configure lefthook`                       |
| `revert`   | Reverter commit                           | `revert: feat(chores): add like to chore occurrence`    |

**Breaking change:** `feat(api)!: rename chores endpoints` + footer `BREAKING CHANGE: ...`.

## Pull Requests

- Título no formato Conventional Commit (vira a mensagem do squash).
- Descrição: o que muda, requisitos atendidos (`TASK-01`, `RN-TASK-05`), como testar, prints de tela quando houver UI.
- Checklist do template `.github/pull_request_template.md`.
- Um PR = uma entrega coesa. PRs grandes devem ser divididos.

## Configuração recomendada do GitHub

- Proteção da `main`: exigir PR, status checks (`commitlint`, `branch-name`, builds), histórico linear, sem force push.
- Merge permitido: **apenas squash**; excluir branch automaticamente após merge.
