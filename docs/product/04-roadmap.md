# 04 — Roadmap

Desenvolvimento em fases para evitar construir todos os módulos simultaneamente. Cada item vira uma ou mais branches `feat/<slug>`.

```mermaid
flowchart LR
    F0["Fase 0<br/>Fundação"] --> F1["Fase 1<br/>Estrutura e colaboração<br/>(MVP)"]
    F1 --> F2["Fase 2<br/>Administração financeira"]
    F2 --> F3["Fase 3<br/>Organização doméstica"]
    F3 --> F4["Fase 4<br/>Evolução e inteligência"]
    F4 --> F5["Fase 5<br/>Apps nativos"]
```

## Fase 0 — Fundação (em andamento)

| Entrega                                                                                       | Branch sugerida       | Status |
| --------------------------------------------------------------------------------------------- | --------------------- | ------ |
| Monorepo, convenções, knowledge base                                                          | `feat/project-setup`  | ✅     |
| Esqueleto do back-end .NET 10 (host, building blocks, health, OpenAPI, testes de arquitetura) | `feat/api-skeleton`   | ✅     |
| Esqueleto do front-end Expo (rotas, tema, i18n, api-client)                                   | `feat/app-skeleton`   | ✅     |
| CI (build/test) e CD (Cloud Run + Vercel), banco Neon com branches                            | `feat/ci-cd-pipeline` | ⏳     |

## Fase 1 — Estrutura e colaboração (MVP)

| Entrega                                                        | Requisitos           | Branch sugerida               |
| -------------------------------------------------------------- | -------------------- | ----------------------------- |
| Cadastro, login, logout, recuperação de senha                  | AUTH-01..07          | `feat/identity-auth`          |
| Perfil do usuário                                              | AUTH-08              | `feat/identity-profile`       |
| Criar/editar residência, configurações                         | HOME-01..04          | `feat/households-core`        |
| Convites e entrada de moradores; gestão de membros             | HOME-05..11          | `feat/households-invitations` |
| Tarefas: CRUD, responsáveis, recorrência, conclusão, histórico | TASK-10..19          | `feat/chores-core`            |
| Curtidas e comentários                                         | TASK-01..07          | `feat/chores-interactions`    |
| Feed de atividades (base)                                      | ACT-01..03           | `feat/activity-feed`          |
| Dashboard inicial                                              | DASH-01..03, DASH-07 | `feat/dashboard-initial`      |
| Notificações in-app (base)                                     | NOTIF-01..03         | `feat/notifications-in-app`   |

**Critério de saída:** uma residência real usa o app por 4 semanas para gerir suas tarefas.

## Fase 2 — Administração financeira

Receitas e despesas · despesas fixas · divisão de contas · controle de pagamentos e vencimentos · calculadora financeira · resumo/relatórios mensais. Requisitos `FIN-*`.

## Fase 3 — Organização doméstica

Agenda compartilhada (`AGD-*`) · lista de compras (`SHOP-*`) · pendências e lembretes (`REM-*`) · reclamações e melhorias (`ISS-*`) · notificações por e-mail/push.

## Fase 4 — Evolução e inteligência

Metas e objetivos (`GOAL-*`) · relatórios avançados · histórico de participação · notificações inteligentes · gamificação opcional das tarefas · tempo real (SignalR).

## Fase 5 — Apps nativos

Build Android/iOS via EAS a partir do mesmo código · push nativo (FCM/APNs) · armazenamento seguro de tokens · publicação nas lojas · suporte offline (RNF-19).

## Infraestrutura por fase

| Fase   | Front                               | Back                                                        | Banco                    |
| ------ | ----------------------------------- | ----------------------------------------------------------- | ------------------------ |
| 0–4    | Vercel                              | Cloud Run (escala a zero)                                   | Neon (free/launch)       |
| Escala | Vercel ou VPS/AWS (CloudFront + S3) | Cloud Run com instância mínima, VPS ou AWS (ECS/App Runner) | Neon (plano pago) ou RDS |
