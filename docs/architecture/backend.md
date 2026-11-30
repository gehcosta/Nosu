# Arquitetura — Back-end (.NET 10)

## Stack

| Preocupação     | Escolha                                                                                                                                              |
| --------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| Runtime         | .NET 10 (LTS), C# 14, `Nullable` e `TreatWarningsAsErrors` habilitados                                                                               |
| Web             | ASP.NET Core **Minimal APIs**, endpoints agrupados por módulo (`MapGroup`)                                                                           |
| Solução         | `Nosu.slnx`, `Directory.Build.props`, **Central Package Management** (`Directory.Packages.props`)                                                    |
| Casos de uso    | CQRS leve com **Mediator** (source generator, MIT) + pipeline behaviors (validação, logging, transação)                                              |
| Validação       | FluentValidation                                                                                                                                     |
| Erros           | Result pattern (`Result`/`Result<T>` + `Error`) → **ProblemDetails** (RFC 9457)                                                                      |
| Persistência    | EF Core 10 + Npgsql; um `DbContext` e um **schema** Postgres por módulo                                                                              |
| Autenticação    | ASP.NET Core Identity (`AddIdentityCore` + Argon2id) + **JWT Bearer** (sessão validada por requisição) + refresh token rotativo (ADR-0006, ADR-0010) |
| OpenAPI         | `Microsoft.AspNetCore.OpenApi` + Scalar (UI em desenvolvimento)                                                                                      |
| Observabilidade | Serilog (JSON) + OpenTelemetry (traces/metrics) → Cloud Logging/Trace                                                                                |
| Resiliência     | `Microsoft.Extensions.Http.Resilience` para chamadas externas                                                                                        |
| Rate limiting   | `Microsoft.AspNetCore.RateLimiting` (auth e escrita)                                                                                                 |
| Testes          | xUnit v3, Shouldly, NSubstitute, NetArchTest, integração em branch do Neon (sem Docker)                                                              |

## Estrutura da solução

```
apps/api/
├── Nosu.slnx
├── Directory.Build.props
├── Directory.Packages.props
├── src/
│   ├── Nosu.Api/                               # Host / composition root
│   │   ├── Program.cs
│   │   ├── Extensions/                         # Registro de módulos, OpenAPI, auth, observabilidade
│   │   └── Middleware/                         # Exceções → ProblemDetails, correlação
│   ├── BuildingBlocks/
│   │   ├── Nosu.SharedKernel/                  # Entity, AggregateRoot, ValueObject, Result, Error, IDomainEvent, IClock
│   │   ├── Nosu.BuildingBlocks.Application/    # ICommand/IQuery, behaviors, ICurrentUser, IHouseholdContext
│   │   ├── Nosu.BuildingBlocks.Infrastructure/ # EF base, interceptors (auditoria, soft delete), Outbox, tenancy
│   │   └── Nosu.BuildingBlocks.Presentation/   # Helpers de endpoints, mapeamento Result → HTTP
│   └── Modules/
│       └── <Module>/
│           ├── Nosu.Modules.<Module>.Domain/
│           ├── Nosu.Modules.<Module>.Application/
│           ├── Nosu.Modules.<Module>.Infrastructure/
│           ├── Nosu.Modules.<Module>.Presentation/
│           └── Nosu.Modules.<Module>.Contracts/   # opcional: criado quando outro módulo precisa consumir
└── tests/
    ├── Nosu.ArchitectureTests/
    ├── Nosu.Modules.<Module>.UnitTests/
    └── Nosu.IntegrationTests/
```

## Regras de dependência

```mermaid
flowchart BT
    SK["SharedKernel"]
    D["Module.Domain"] --> SK
    A["Module.Application"] --> D
    A --> BBA["BuildingBlocks.Application"]
    A -. "somente" .-> OC["OtherModule.Contracts"]
    I["Module.Infrastructure"] --> A
    I --> BBI["BuildingBlocks.Infrastructure"]
    P["Module.Presentation"] --> A
    P --> BBP["BuildingBlocks.Presentation"]
    API["Nosu.Api"] --> I
    API --> P
```

| Projeto          | Pode depender de                                                      | Nunca depende de                                  |
| ---------------- | --------------------------------------------------------------------- | ------------------------------------------------- |
| `Domain`         | `SharedKernel`                                                        | EF Core, ASP.NET, outros módulos                  |
| `Application`    | `Domain`, `BuildingBlocks.Application`, `Contracts` de outros módulos | Infrastructure, Presentation, EF Core             |
| `Infrastructure` | `Application`, `BuildingBlocks.Infrastructure`                        | Presentation, outros módulos (exceto `Contracts`) |
| `Presentation`   | `Application`, `BuildingBlocks.Presentation`                          | Infrastructure, Domain diretamente*               |
| `Contracts`      | nada além de tipos primitivos/BCL                                     | qualquer camada interna                           |
| `Nosu.Api`       | `Infrastructure` e `Presentation` de cada módulo                      | —                                                 |

\* Presentation trabalha com comandos, queries e DTOs da Application.

Essas regras são **verificadas automaticamente** em `Nosu.ArchitectureTests` (NetArchTest).

## Padrões por camada

### Domain

- Agregados com invariantes protegidas (setters privados, métodos de comportamento: `occurrence.Complete(memberId, clock)`).
- Value Objects para conceitos com regra (`Email`, `Money`, `RecurrenceRule`).
- Eventos de domínio levantados pelo agregado (`ChoreOccurrenceCompleted`).
- Falhas de regra de negócio retornam `Result` com `Error` tipado — **sem exceções para fluxo**.
- IDs fortemente tipados (`ChoreId`, `HouseholdId`) baseados em `Guid` v7 (ordenável).

### Application

- Um caso de uso = um comando ou query + handler + validator, organizado por **feature folder**:
  ```
  Chores/Application/Occurrences/Complete/
    CompleteOccurrenceCommand.cs
    CompleteOccurrenceCommandHandler.cs
    CompleteOccurrenceCommandValidator.cs
  ```
- Queries podem ler direto via EF (`AsNoTracking`) ou SQL (Dapper) — sem repositórios para leitura.
- Repositórios apenas para agregados (escrita), interfaces definidas aqui e implementadas na Infrastructure.

### Infrastructure

- `DbContext` do módulo com schema próprio (`chores`, `households`…), configurações via `IEntityTypeConfiguration`.
- Global query filter por `HouseholdId` e soft delete.
- Interceptors: auditoria (`CreatedAt/By`, `UpdatedAt/By`), publicação de eventos de domínio, Outbox.
- Migrations por módulo (`dotnet ef migrations add ... --context ChoresDbContext`).

### Presentation

- Endpoints Minimal API por feature: `app.MapGroup("/api/v1/households/{householdId:guid}/chores")`.
- Filtro de endpoint que valida a associação do usuário com a residência (`RequireHouseholdMember`).
- Conversão `Result` → `TypedResults` / ProblemDetails padronizada.

## Comunicação entre módulos

| Necessidade                                                          | Mecanismo                                                                                              |
| -------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------ |
| Consulta síncrona (ex.: Chores precisa saber se um usuário é membro) | Interface pública no `Contracts` do módulo dono (ex.: `IHouseholdMembershipApi`), implementada por ele |
| Reação a fatos (ex.: Activity registrar "tarefa concluída")          | **Evento de integração** publicado via **Outbox** no `Contracts` do módulo emissor                     |

### Outbox no Cloud Run (escala a zero)

1. O evento é gravado na tabela `outbox_messages` do schema do módulo **na mesma transação** da mudança.
2. Após o commit, um despachante em processo tenta entregar imediatamente.
3. Um job do **Cloud Scheduler** chama `POST /internal/outbox/process` periodicamente para reprocessar pendentes.
4. Consumidores são idempotentes (tabela `inbox_messages`).

## Tarefas agendadas

Cloud Run pode escalar a zero, então **não** usamos `BackgroundService` para tarefas periódicas críticas. Endpoints internos (`/internal/...`), protegidos por token OIDC do Cloud Scheduler, executam:

- geração da janela de ocorrências de tarefas;
- disparo de lembretes e alertas de vencimento;
- processamento do Outbox;
- limpeza de tokens e notificações expiradas.

## Convenções de API

- Base: `/api/v1`. Recursos no plural, kebab-case: `/households/{id}/chore-occurrences/{id}/likes`.
- Escopo por residência na rota (ADR-0007).
- `POST` cria (201 + `Location`), `PUT` substitui, `PATCH` para transições pontuais quando fizer sentido, ações de domínio como sub-recursos: `POST .../occurrences/{id}/complete`.
- Paginação por cursor para feeds (`?cursor=...&limit=20`), offset para listas administrativas.
- Erros: ProblemDetails com `type`, `title`, `status`, `detail`, `errors` (validação) e `traceId`.
- Datas em ISO 8601 UTC (`2026-11-07T14:30:00Z`).
