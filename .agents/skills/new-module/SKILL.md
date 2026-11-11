---
name: new-module
description: >-
  Use this skill when creating a new backend bounded-context module under apps/api/src/Modules/<Module> in the Nōsu modular monolith.
---

# New Backend Module (`new-module`)

Use este procedimento ao criar um novo módulo de negócio no back-end `.NET 10`.

## Pré-requisitos

- Estar em uma branch `feat/<slug>`.
- O módulo deve existir na tabela de `docs/architecture/overview.md` e ter documento em `docs/product/modules/`.

## Passos

1. **Estrutura de pastas e projetos**
   Crie em `apps/api/src/Modules/<Module>/`:
   - `Nosu.Modules.<Module>.Domain`
   - `Nosu.Modules.<Module>.Application`
   - `Nosu.Modules.<Module>.Infrastructure`
   - `Nosu.Modules.<Module>.Presentation`
   - `Nosu.Modules.<Module>.Contracts` *(apenas se outro módulo precisar consumir APIs ou eventos deste módulo)*

   E em `apps/api/tests/`:
   - `Nosu.Modules.<Module>.UnitTests`

2. **Referências permitidas (Clean Architecture)**
   - `Domain` → `Nosu.SharedKernel`
   - `Application` → `Domain`, `Nosu.BuildingBlocks.Application`, `Contracts` de outros módulos
   - `Infrastructure` → `Application`, `Nosu.BuildingBlocks.Infrastructure`
   - `Presentation` → `Application`, `Nosu.BuildingBlocks.Presentation`
   - `Nosu.Api` → `Infrastructure` e `Presentation` do módulo

3. **Banco de dados e isolamento**
   - Crie `<Module>DbContext` em `Infrastructure` usando schema próprio em `snake_case` (`builder.HasDefaultSchema("<module_snake>")`).
   - Aplique os global query filters de `HouseholdId` e soft delete.

4. **Registro e verificação**
   - Adicione os projetos ao `apps/api/Nosu.slnx`.
   - Exponha `Add<Module>Module(IServiceCollection, IConfiguration)` e `Map<Module>Endpoints(IEndpointRouteBuilder)`.
   - Inclua o módulo nos testes de `Nosu.ArchitectureTests` e execute `dotnet test apps/api/Nosu.slnx`.
