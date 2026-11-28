# Knowledge Base — Nōsu

Base de conhecimento do projeto. Serve a pessoas e a agentes de IA. É **viva**: cada implementação aprofunda o documento do módulo correspondente.

## Índice

### Produto (`product/`)

- [00 — Visão do produto](product/00-visao.md)
- [01 — Glossário (pt-BR ↔ código)](product/01-glossario.md)
- [02 — Perfis e permissões](product/02-perfis-e-permissoes.md)
- [03 — Requisitos gerais e não funcionais](product/03-requisitos-gerais.md)
- [04 — Roadmap e fases](product/04-roadmap.md)
- Módulos:
  - [01 — Identidade e acesso](product/modules/01-identidade-e-acesso.md) · `AUTH`
  - [02 — Residências e moradores](product/modules/02-residencias-e-moradores.md) · `HOME`
  - [03 — Tarefas domésticas](product/modules/03-tarefas-domesticas.md) · `TASK`
  - [04 — Financeiro doméstico](product/modules/04-financeiro.md) · `FIN`
  - [05 — Agenda compartilhada](product/modules/05-agenda.md) · `AGD`
  - [06 — Lista de compras](product/modules/06-lista-de-compras.md) · `SHOP`
  - [07 — Reclamações e melhorias](product/modules/07-reclamacoes-e-melhorias.md) · `ISS`
  - [08 — Metas e objetivos](product/modules/08-metas.md) · `GOAL`
  - [09 — Pendências e lembretes](product/modules/09-pendencias-e-lembretes.md) · `REM`
  - [10 — Dashboard](product/modules/10-dashboard.md) · `DASH`
  - [11 — Notificações e atividades](product/modules/11-notificacoes-e-atividades.md) · `NOTIF` / `ACT`

### Arquitetura (`architecture/`)

- [Visão geral](architecture/overview.md)
- [Back-end](architecture/backend.md)
- [Front-end](architecture/frontend.md)
- [Dados](architecture/data.md)
- [Segurança](architecture/security.md)
- [Infraestrutura e deploy](architecture/infrastructure.md)
- [ADRs — registro de decisões](architecture/adr/README.md)

### Engenharia (`engineering/`)

- [Setup local](engineering/local-setup.md)
- [Fluxo Git e commits](engineering/git-workflow.md)
- [Padrões de código](engineering/coding-standards.md)
- [Estratégia de testes](engineering/testing.md)

## Convenções desta base

| Item                    | Formato            | Exemplo      |
| ----------------------- | ------------------ | ------------ |
| Requisito funcional     | `<MÓDULO>-<nn>`    | `TASK-03`    |
| Regra de negócio        | `RN-<MÓDULO>-<nn>` | `RN-TASK-02` |
| Requisito não funcional | `RNF-<nn>`         | `RNF-04`     |
| Decisão arquitetural    | `ADR-<nnnn>`       | `ADR-0003`   |

**Status de requisito:** `Proposto` → `Refinado` (critérios de aceite escritos) → `Implementado`.

**Nível de detalhe:** os módulos começam **generalistas**. Ao iniciar a implementação de um módulo, a seção "Detalhamento" é expandida com critérios de aceite, fluxos e modelos — antes do código.
