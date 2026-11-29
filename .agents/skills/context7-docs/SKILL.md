---
name: context7-docs
description: >-
  Use this skill before writing, upgrading, refactoring, or debugging code that relies on external libraries and frameworks in the Nōsu tech stack (.NET 10, ASP.NET Core Minimal APIs, EF Core 10, Npgsql, Mediator 3, FluentValidation 12, xUnit v3, ModelContextProtocol, Expo SDK 58, Expo Router, React 19, React Native 0.88, TanStack Query v5, Zustand v5, React Hook Form v7, Zod v4, NativeWind v4, Reanimated v4, openapi-typescript v7, Turborepo, Neon PostgreSQL). Guides accurate Context7 MCP lookups while enforcing Nōsu architectural invariants.
---

# Documentação Atualizada da Stack via Context7 (`context7-docs`)

Use este guia sempre que precisar consultar APIs, configurações, _breaking changes_ ou exemplos de bibliotecas da stack do Nōsu por meio do servidor MCP **Context7** (`nosu-context7` ou plugin global `Context7`).

## 1. Fluxo de consulta no Context7

1. **Confirme a versão exata instalada no monorepo antes de consultar**
   - Back-end `.NET 10`: `global.json` e `apps/api/Directory.Packages.props`
   - Ferramentas MCP `.NET 10`: `tools/Directory.Packages.props`
   - Front-end Expo / RN: `apps/app/package.json` e `packages/ui/package.json`
   - Cliente de API e monorepo: `packages/api-client/package.json` e `package.json`

2. **Resolva o identificador da biblioteca (`resolve-library-id`)**
   - Informe o nome oficial da biblioteca em `libraryName` e descreva claramente o objetivo técnico em `query`.
   - Os IDs listados na Seção 2 servem como referência rápida; se um ID retornar vazio ou desatualizado, execute `resolve-library-id` para obter o identificador canônico atual no índice do Context7.

3. **Busque um conceito por vez (`query-docs`)**
   - Evite consultas genéricas com vários assuntos misturados (ex.: _"autenticação, banco e validação"_).
   - Inclua a **versão principal** do pacote na pergunta (ex.: _"Zod v4 object schema custom validation error message"_, _"EF Core 10 Npgsql PostgreSQL xmin concurrency token configuration"_, _"Expo Router SDK 58 protected route groups"_).

---

## 2. Catálogo de tecnologias do Nōsu para o Context7

### 2.1 Back-end (`apps/api` — .NET 10 / C# 14)

| Tecnologia / Pacote                                                   | Versão no Nōsu | Busca / ID típico no Context7                                   | Pontos de atenção na consulta                                                                                                     |
| --------------------------------------------------------------------- | -------------- | --------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------- |
| **ASP.NET Core Minimal APIs / OpenAPI / JWT**                         | `10.0.x`       | `/dotnet/aspnetcore`                                            | `TypedResults`, `ProblemDetails` (RFC 9457), `RouteGroupBuilder`, endpoint filters, `Microsoft.AspNetCore.OpenApi`                |
| **Entity Framework Core** (`Microsoft.EntityFrameworkCore`)           | `10.0.x`       | `/dotnet/efcore`                                                | `IEntityTypeConfiguration<T>`, global query filters, interceptors (`SaveChangesInterceptor`), projeções `AsNoTracking`            |
| **Npgsql EF Core Provider** (`Npgsql.EntityFrameworkCore.PostgreSQL`) | `10.0.x`       | `/npgsql/efcore.pg`                                             | `UseXminAsConcurrencyToken()`, `timestamptz`, índices parciais (`HasFilter`), `numeric(18,2)`                                     |
| **EFCore.NamingConventions**                                          | `10.0.x`       | `EFCore.NamingConventions` / `/efcore/efcore.namingconventions` | `UseSnakeCaseNamingConvention()` combinada com schemas isolados e nomes explícitos de constraints                                 |
| **Mediator (Source Generator)** (`Mediator.Abstractions`)             | `3.0.x`        | `/martinothamar/mediator`                                       | Atenção: **não é MediatR**; usa `Mediator.SourceGenerator` v3 (`IRequest<T>`, `IRequestHandler<TReq, TRes>`, `IPipelineBehavior`) |
| **FluentValidation**                                                  | `12.2.x`       | `/fluentvalidation/fluentvalidation`                            | Validação assíncrona, regras compostas e integração via DI sem disparar exceções para controle de fluxo                           |
| **Resiliência HTTP** (`Microsoft.Extensions.Http.Resilience`)         | `10.x`         | `/dotnet/extensions`                                            | `AddStandardResilienceHandler`, timeout, retry com _jitter_ e circuit breaker para Resend / Push                                  |
| **OpenTelemetry .NET**                                                | `1.21.x`       | `/open-telemetry/opentelemetry-dotnet`                          | Instrumentação ASP.NET Core / HttpClient, propagação de `traceId` e exportação para Cloud Trace                                   |
| **Serilog** (`Serilog.AspNetCore`)                                    | `10.0.x`       | `/serilog/serilog-aspnetcore`                                   | JSON estruturado no `stdout`, enriquecimento com `CorrelationId` e redação de dados sensíveis                                     |
| **Scalar** (`Scalar.AspNetCore`)                                      | `3.3.x`        | `/scalar/scalar`                                                | `MapScalarApiReference()` integrado ao documento OpenAPI nativo do .NET 10                                                        |

### 2.2 Testes .NET e Servidor MCP (`apps/api/tests`, `tools/`)

| Tecnologia / Pacote             | Versão no Nōsu | Busca / ID típico no Context7      | Pontos de atenção na consulta                                                                             |
| ------------------------------- | -------------- | ---------------------------------- | --------------------------------------------------------------------------------------------------------- |
| **xUnit v3** (`xunit.v3`)       | `4.0.x`        | `/xunit/xunit`                     | **xUnit v3** sobre `Microsoft.Testing.Platform` (`TestContext.Current.CancellationToken`, fixtures novas) |
| **Shouldly**                    | `4.3.x`        | `/shouldly/shouldly`               | Asserções fluentes legíveis (`result.IsSuccess.ShouldBeTrue()`)                                           |
| **NSubstitute**                 | `6.2.x`        | `/nsubstitute/nsubstitute`         | Mocks de repositórios, `IHouseholdContext` e `TimeProvider`                                               |
| **NetArchTest.Rules**           | `1.3.x`        | `NetArchTest.Rules`                | Regras de dependência entre camadas Clean Architecture e isolamento entre módulos                         |
| **ModelContextProtocol C# SDK** | `2.4.x`        | `/modelcontextprotocol/csharp-sdk` | `[McpServerToolType]`, `[McpServerTool]`, transporte stdio/pipe e fluxos de confirmação (_elicitation_)   |

### 2.3 Front-end Multiplataforma (`apps/app`, `packages/ui`)

| Tecnologia / Pacote                          | Versão no Nōsu    | Busca / ID típico no Context7                | Pontos de atenção na consulta                                                                                       |
| -------------------------------------------- | ----------------- | -------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| **Expo SDK & Módulos** (`expo`, `expo-*`)    | `~58.x`           | `/expo/expo`                                 | **Expo SDK 58**, `expo-secure-store`, `expo-linking`, exportação web estática/SPA (`expo export -p web`)            |
| **Expo Router** (`expo-router`)              | `~58.x`           | `/expo/expo` (tópico `expo-router`)          | Route groups `(auth)`, `(onboarding)`, `(app)`, layouts tipados e proteção de rotas                                 |
| **React 19 & React Native**                  | `19.3` / `0.88`   | `/facebook/react` · `/facebook/react-native` | Primitivas `View`, `Text`, `Pressable`, acessibilidade (`accessibilityRole`/`accessibilityLabel`), Nova Arquitetura |
| **NativeWind & Tailwind CSS**                | `4.2.x` / `3.4`   | `/nativewind/nativewind`                     | `className` em componentes RN, `react-native-css-interop`, tokens de tema e breakpoints responsivos                 |
| **TanStack Query** (`@tanstack/react-query`) | `^5.108.x`        | `/tanstack/query`                            | **v5** (objeto único em `useQuery`/`useMutation`, `placeholderData`, updates otimistas com `onMutate` + rollback)   |
| **Zustand**                                  | `^5.1.x`          | `/pmndrs/zustand`                            | **v5** (`create<State>()(...)`, seletores finos; estado mínimo: sessão em memória, residência ativa, preferências)  |
| **Zod**                                      | `^4.6.x`          | `/colinhacks/zod`                            | **Zod v4** — atenção às mudanças da v3 para v4 (validadores top-level como `z.email()`, `z.uuid()`, API de erros)   |
| **React Hook Form + Resolvers**              | `^7.92.x`         | `/react-hook-form/react-hook-form`           | `Controller` com inputs React Native e `@hookform/resolvers/zod` compatível com Zod v4                              |
| **i18next & react-i18next**                  | `^27.x` / `^18`   | `/i18next/react-i18next`                     | Namespaces tipados em `pt-BR`, interpolação e pluralização                                                          |
| **date-fns & @date-fns/tz**                  | `^4.4.x` / `^1.5` | `/date-fns/date-fns`                         | **date-fns v4** tem suporte nativo a fuso horário via `@date-fns/tz` (`TZDate` — não usar `date-fns-tz` legado!)    |
| **Reanimated & Gesture Handler**             | `4.7.x` / `3.3`   | `/software-mansion/react-native-reanimated`  | **Reanimated v4** + `react-native-worklets` e **Gesture Handler v3** (`GestureDetector`)                            |

### 2.4 Contrato de API, Monorepo e Infraestrutura (`packages/api-client`, `infra/`)

| Tecnologia / Pacote                    | Versão no Nōsu    | Busca / ID típico no Context7    | Pontos de atenção na consulta                                                                |
| -------------------------------------- | ----------------- | -------------------------------- | -------------------------------------------------------------------------------------------- |
| **openapi-typescript & openapi-fetch** | `^7.13` / `^0.17` | `/openapi-ts/openapi-typescript` | Geração de tipos a partir do OpenAPI 3.1 e middlewares de autenticação/refresh no `client`   |
| **Turborepo** (`turbo`)                | `^2.5.x`          | `/vercel/turborepo`              | Configuração `tasks` (no Turborepo v2 `pipeline` foi substituído por `tasks`), cache e grafo |
| **Neon Serverless Postgres**           | PostgreSQL        | `/neondatabase/website`          | Connection pooling PgBouncer vs conexão direta para migrations, _branching_ por ambiente/PR  |
| **Vercel**                             | Edge / Static     | `/vercel/vercel`                 | `vercel.json` rewrites `/api/:path*` para o Cloud Run preservando cookies _first-party_      |

---

## 3. Filtro obrigatório: Exemplos do Context7 vs. Regras do Nōsu

Snippets de documentação oficial demonstram o uso genérico da biblioteca, mas **frequentemente violam decisões arquiteturais do Nōsu**. Ao adaptar qualquer exemplo obtido via Context7, aplique sempre esta conversão:

| Se o exemplo externo mostrar…                        | No Nōsu você DEVE fazer…                                                                                        |
| ---------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| `DateTime.Now` ou `DateTime.UtcNow`                  | Injetar `TimeProvider` e usar `DateTimeOffset` em UTC (ou `DateOnly` para datas civis sem hora)                 |
| `Guid.NewGuid()` ou chave primária `int`             | `Guid.CreateVersion7()` encapsulado em `readonly record struct <Entity>Id(Guid)`                                |
| `throw new ...` para validação/regra de negócio      | Retornar `Result` / `Result<T>` e mapear falhas para `ProblemDetails` (RFC 9457)                                |
| `app.Services...Database.Migrate()` no startup       | **Jamais** migrar no startup; migrations rodam apenas no CI/CD com connection string **direta** do Neon         |
| Tabelas no schema `public` ou FK entre módulos       | Um `<Module>DbContext` e um schema `snake_case` por módulo, `household_id` indexado à esquerda e sem FK cruzada |
| `BackgroundService` / fila em memória                | **Transactional Outbox** no Postgres + endpoint `/internal/...` acionado pelo Cloud Scheduler com OIDC          |
| `fetch('/api/...')` dentro de `useQuery`             | Consumir exclusivamente via `@nosu/api-client` (`openapi-fetch` gerado de `apps/api/openapi/v1.json`)           |
| `<div>`, `<button>`, `<input>` em telas do app       | Primitivas React Native (`View`, `Text`, `Pressable`, `TextInput`) estilizadas com NativeWind                   |
| `localStorage.setItem('token', ...)`                 | Access token **somente em memória** (Zustand); refresh token em cookie `httpOnly` (web) ou `expo-secure-store`  |
| Textos de interface fixos em inglês/português no JSX | Chaves de tradução via `useTranslation` em `apps/app/src/locales/pt-BR/`                                        |
| `date-fns-tz` (`utcToZonedTime`)                     | `@date-fns/tz` (`TZDate`) nativo do **date-fns v4**                                                             |
| `MediatR` (`IMediator` do pacote Jimmy Bogard)       | `Mediator` v3 (`Mediator.Abstractions` + `Mediator.SourceGenerator`)                                            |
