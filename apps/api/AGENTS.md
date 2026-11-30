# AGENTS.md — apps/api (.NET 10)

Regras para trabalhar no back-end. Complementa o `AGENTS.md` da raiz. Referência completa: `docs/architecture/backend.md`.

> **Status:** fundação e primeiro módulo de negócio (`Identity`) implementados (`Nosu.Api`, `BuildingBlocks`, `Nosu.Modules.Identity.*`, migration `InitialIdentitySchema`, `ArchitectureTests`, `Identity.UnitTests` e testes de integração no Neon). Ao adicionar novos módulos, siga o modelo do `Identity` e a skill `new-module`.

## Estrutura

```
apps/api/
├── Nosu.slnx · Directory.Build.props · Directory.Packages.props
├── src/Nosu.Api/                      # composition root
├── src/BuildingBlocks/Nosu.*          # SharedKernel, Application, Infrastructure, Presentation
├── src/Modules/<Module>/Nosu.Modules.<Module>.{Domain|Application|Infrastructure|Presentation|Contracts}
└── tests/                             # ArchitectureTests, <Module>.UnitTests, IntegrationTests
```

## Regras

1. **Dependências**: Domain → SharedKernel; Application → Domain (+ Contracts de outros módulos); Infrastructure/Presentation → Application; Api → Infrastructure + Presentation. Nunca referencie internals de outro módulo.
2. **Pacotes NuGet** apenas via `Directory.Packages.props` (Central Package Management) — sem versão no `.csproj`.
3. **Casos de uso** em feature folders (`<Aggregate>/<UseCase>/Command|Query + Handler + Validator`).
4. **Erros de negócio** via `Result`/`Error`; nunca `throw` para regra de negócio.
5. **Tempo** via `TimeProvider`; **IDs** via `Guid.CreateVersion7()` encapsulados em IDs tipados.
6. **Multi-tenancy**: endpoints de negócio em `MapGroup("/api/v1/households/{householdId:guid}/...")` com o filtro de associação; `HouseholdId` vem de `IHouseholdContext`, nunca do corpo da requisição.
7. **EF Core e PostgreSQL**: um `DbContext` e um schema por módulo; tabelas no plural e colunas em `snake_case` (ver Seção 5 do `AGENTS.md` raiz: PK `id`, tenant `household_id`, instantes `_at` em `timestamptz` UTC, datas `_date`, booleanos `is_`/`has_`, dinheiro `<ctx>_amount numeric(18,2)` + `currency char(3)`, enums como string, `xmin` para concorrência); índices compostos iniciando por `household_id`; constraints únicas parciais `WHERE deleted_at IS NULL` quando houver soft delete; proibido `Database.Migrate()` no startup.
8. **Endpoints** retornam `TypedResults`; erros como ProblemDetails; todo endpoint tem `WithName`, `WithSummary` e tipos de resposta para um OpenAPI completo (ele gera o client do front).
9. **Testes** acompanham toda mudança: unitários para Domain/Application, integração para endpoints, incluindo teste de acesso entre residências.
10. **Sem Docker**: imagem gerada por `dotnet publish -t:PublishContainer`; integração usa branch do Neon.

## Comandos

```powershell
dotnet build Nosu.slnx
dotnet test --solution Nosu.slnx
dotnet format Nosu.slnx
dotnet run --project src/Nosu.Api
dotnet tool run dotnet-ef migrations add <Name> --project src/Modules/<M>/Nosu.Modules.<M>.Infrastructure --startup-project src/Nosu.Api --context <M>DbContext
```
