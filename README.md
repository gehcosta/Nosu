# Nōsu

> **Nossa casa. Nossa responsabilidade.**
> Organizar. Compartilhar. Cuidar.

Plataforma de organização e administração doméstica compartilhada. Centraliza tarefas, finanças, agenda, compras, reclamações, metas e lembretes de quem divide uma residência — com colaboração entre os moradores no centro da experiência.

## Status

🚧 **Fase 0 — Preparação do ambiente.** Próximo marco: MVP (Fase 1 — Estrutura e colaboração). Veja o [roadmap](docs/product/04-roadmap.md).

## Stack

| Camada                                   | Tecnologia                                                                  | Hospedagem                          |
| ---------------------------------------- | --------------------------------------------------------------------------- | ----------------------------------- |
| Front-end (web responsivo → Android/iOS) | Expo + React Native Web + Expo Router, TypeScript                           | Vercel (web) · EAS (nativo, futuro) |
| Back-end                                 | .NET 10 · ASP.NET Core Minimal APIs · monólito modular + Clean Architecture | Google Cloud Run                    |
| Banco de dados                           | PostgreSQL                                                                  | Neon                                |
| Monorepo                                 | pnpm workspaces + Turborepo · Lefthook · commitlint                         | GitHub                              |

Detalhes e justificativas em [docs/architecture](docs/architecture/overview.md) e nos [ADRs](docs/architecture/adr/README.md).

## Estrutura

```
nosu/
├── AGENTS.md          # Regras para agentes de IA (comece por aqui)
├── .agents/skills/    # Fluxos executáveis por IA (nova feature, novo módulo, ADR…)
├── docs/              # Knowledge base: produto, arquitetura, engenharia
├── apps/
│   ├── api/           # Back-end .NET 10
│   └── app/           # Front-end Expo (web + nativo)
├── packages/          # Pacotes TS compartilhados (api-client, ui, config)
├── tools/             # Servidor MCP em .NET 10 para suporte técnico e E2E (Queryn, etc.)
├── infra/             # Configuração de deploy (Cloud Run, Vercel, Neon)
└── scripts/           # Utilitários do repositório
```

## Primeiros passos

Veja [docs/engineering/local-setup.md](docs/engineering/local-setup.md).

```powershell
winget install Microsoft.DotNet.SDK.10
npm i -g pnpm
pnpm install        # instala dependências e os git hooks (Lefthook)
```

## Como contribuir

- Toda implementação nasce em uma branch `feat/<slug>` a partir de `main`.
- Commits seguem **Conventional Commits em inglês**: `feat(chores): add comments to chore occurrence`.
- PR para `main` com squash merge.

Guia completo: [docs/engineering/git-workflow.md](docs/engineering/git-workflow.md).
