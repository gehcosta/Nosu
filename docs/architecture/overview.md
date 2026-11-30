# Arquitetura — Visão geral

## Princípios

1. **Monólito modular** — um único deployável no back-end, dividido em módulos de negócio com fronteiras explícitas. Microsserviços somente se houver necessidade real (ADR-0002).
2. **Clean Architecture por módulo** — o domínio não depende de frameworks; detalhes técnicos ficam nas bordas (ADR-0003).
3. **Contrato primeiro** — o OpenAPI do back-end gera o cliente TypeScript do front.
4. **Código único no front** — Expo/React Native atende web, Android e iOS (ADR-0005).
5. **Portabilidade** — Cloud Run, Vercel e Neon são escolhas de custo/velocidade, não amarras: tudo é migrável para VPS/AWS (RNF-14).
6. **Segurança por padrão** — isolamento por residência em todas as camadas (ADR-0007).

## Contexto (C4 — nível 1)

```mermaid
flowchart LR
    morador(["Morador"])
    nosu["Nōsu"]
    email["Provedor de e-mail<br/>(Resend)"]
    push["Push<br/>(Web Push / FCM / APNs)"]
    morador -- "usa via navegador/celular" --> nosu
    nosu -- "convites, recuperação de senha" --> email
    nosu -- "notificações" --> push
```

## Containers (C4 — nível 2)

```mermaid
flowchart TB
    subgraph Cliente
      web["App Web (Expo + RN Web)<br/>Vercel"]
      mobile["Apps Android/iOS (futuro)<br/>EAS"]
    end
    subgraph GCP["Google Cloud"]
      api["API .NET 10<br/>Cloud Run (southamerica-east1)"]
      sched["Cloud Scheduler<br/>(recorrências, lembretes, outbox)"]
      secrets["Secret Manager"]
      logs["Cloud Logging / Trace"]
    end
    db[("Neon Postgres<br/>(branches: main, dev, PRs)")]

    web -- "HTTPS /api (rewrite Vercel)" --> api
    mobile -- "HTTPS + JWT" --> api
    sched -- "HTTP autenticado (OIDC)" --> api
    api --> db
    api --> secrets
    api --> logs
```

## Módulos do back-end

| Módulo          | Responsabilidade                                                             | Fase  |
| --------------- | ---------------------------------------------------------------------------- | ----- |
| `Identity`      | Usuários, credenciais Argon2id, sessões JWT, RBAC, menus, auditoria e perfil | 1     |
| `Households`    | Residências, membros, papéis, convites, configurações                        | 1     |
| `Chores`        | Tarefas, ocorrências, curtidas, comentários                                  | 1     |
| `Activity`      | Feed de atividades                                                           | 1     |
| `Notifications` | Notificações in-app, e-mail, push                                            | 1 → 5 |
| `Dashboard`     | Composição de leitura para a página inicial                                  | 1 → 4 |
| `Finance`       | Financeiro doméstico                                                         | 2     |
| `Calendar`      | Agenda                                                                       | 3     |
| `Shopping`      | Lista de compras                                                             | 3     |
| `Issues`        | Reclamações e melhorias                                                      | 3     |
| `Reminders`     | Pendências, avisos e lembretes                                               | 3     |
| `Goals`         | Metas e objetivos                                                            | 4     |

## Documentos detalhados

- [Back-end](backend.md) · [Front-end](frontend.md) · [Dados](data.md) · [Segurança](security.md) · [Infraestrutura](infrastructure.md) · [ADRs](adr/README.md)
