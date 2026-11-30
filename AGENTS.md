# AGENTS.md — Nōsu

Instruções obrigatórias para agentes de IA e pessoas desenvolvedoras que trabalham neste repositório. Leia antes de qualquer alteração.

## 1. O projeto em uma frase

**Nōsu** é uma plataforma web responsiva (futuramente Android/iOS) para moradores de uma mesma residência administrarem juntos tarefas, finanças, agenda, compras, reclamações, metas e lembretes. O diferencial é a **colaboração**: tarefas recebem curtidas e comentários.

## 2. Mapa da knowledge base (fonte da verdade)

| Preciso saber…                                   | Leia                                     |
| ------------------------------------------------ | ---------------------------------------- |
| Visão, público e princípios do produto           | `docs/product/00-visao.md`               |
| Termos do domínio (pt-BR ↔ código em inglês)     | `docs/product/01-glossario.md`           |
| Perfis e permissões                              | `docs/product/02-perfis-e-permissoes.md` |
| Requisitos gerais e não funcionais               | `docs/product/03-requisitos-gerais.md`   |
| Fases e o que está no MVP                        | `docs/product/04-roadmap.md`             |
| Requisitos e regras de um módulo                 | `docs/product/modules/*.md`              |
| Arquitetura geral                                | `docs/architecture/overview.md`          |
| Back-end / Front-end / Dados / Segurança / Infra | `docs/architecture/*.md`                 |
| Decisões já tomadas (não reabrir sem motivo)     | `docs/architecture/adr/`                 |
| Git, commits, código, testes, setup local        | `docs/engineering/*.md`                  |
| Documentação oficial da stack por versão (MCP)   | `.agents/skills/context7-docs/SKILL.md`  |

Regras específicas por app: `apps/api/AGENTS.md` e `apps/app/AGENTS.md`.

## 3. Regras invioláveis

1. **Idioma**
   - Código, identificadores, schemas/tabelas/colunas de banco, rotas HTTP, métricas, nomes de branch e **mensagens de commit: inglês**.
   - Documentação (`docs/`, READMEs, ADRs) e textos de UI (via i18n): **pt-BR**.
   - Use sempre `docs/product/01-glossario.md` para traduzir termos do domínio. Não invente sinônimos; se surgir termo novo, adicione-o ao glossário no mesmo PR.
2. **Git**
   - Branches permitidas: apenas `main` e `feat/<slug-kebab-case>`. Nunca commitar direto na `main`.
   - Commits semânticos (Conventional Commits): `type(scope): subject` — inglês, minúsculas, imperativo, sem ponto final, ≤ 100 caracteres.
   - Tipos aceitos: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
   - Commits pequenos, atômicos e coesos; um assunto por commit.
3. **Arquitetura**
   - Back-end é um **monólito modular** em `.NET 10` com **Clean Architecture por módulo** (`Domain`, `Application`, `Infrastructure`, `Presentation` e opcionalmente `Contracts`).
   - Um módulo **nunca** referencia camadas internas de outro módulo — apenas seu projeto `Contracts` (interfaces públicas ou eventos de integração).
   - Regras de negócio vivem no **Domain**; orquestração no **Application**; detalhes técnicos no **Infrastructure**; transporte HTTP no **Presentation**.
4. **Multi-tenancy (isolamento por residência)**
   - Todo dado de negócio pertence a uma **residência** (`HouseholdId`). Nenhuma consulta, comando ou cache pode misturar ou retornar dados de outra residência.
   - Toda rota de negócio é escopada na URL: `/api/v1/households/{householdId}/...`, validada por filtro de associação ativa. Acesso de não-membro retorna **404** (nunca 403, para não revelar a existência da residência — ADR-0007).
5. **Contrato de API**
   - O OpenAPI (`apps/api/openapi/v1.json`) gerado pelo back-end é a única fonte do contrato. O front consome exclusivamente via `@nosu/api-client` (gerado — proibido editar `schema.gen.ts` à mão ou usar `fetch` solto).
6. **Segredos e configuração**
   - Nunca commitar connection strings, chaves privadas, JWT secrets, API keys ou dados pessoais. Use `dotnet user-secrets`, `.env.local` (ignorado pelo Git), **GCP Secret Manager** (API) e **Vercel Environment Variables** (Web).
   - Variáveis `EXPO_PUBLIC_*` são embutidas no bundle público do cliente: **jamais** coloque segredos nelas.
7. **Sem Docker**
   - O ambiente local e o CI não usam Docker. Banco de desenvolvimento/testes usa **branches do Neon**; imagens OCI para o Cloud Run são geradas com `dotnet publish -t:PublishContainer` (ADR-0008).

## 4. Padrões de nomenclatura (código, API e eventos)

### Back-end (.NET 10 / C# 14)

| Elemento                  | Padrão                                         | Exemplo                                        |
| ------------------------- | ---------------------------------------------- | ---------------------------------------------- |
| Projetos de módulo        | `Nosu.Modules.<Module>.<Layer>`                | `Nosu.Modules.Chores.Domain`                   |
| Classes concretas         | `PascalCase`, `sealed` por padrão              | `public sealed class ChoreOccurrence`          |
| Interfaces                | Prefixo `I` + `PascalCase`                     | `IChoreRepository`, `IHouseholdContext`        |
| Campos privados           | `_camelCase`                                   | `private readonly List<IDomainEvent> _events`  |
| IDs fortemente tipados    | `readonly record struct <Entity>Id(Guid)`      | `ChoreId`, `HouseholdId`, `UserId` (UUID v7)   |
| Comandos / Queries        | `<Verb><Noun>Command` / `Get\|List<Noun>Query` | `CompleteOccurrenceCommand`, `ListChoresQuery` |
| Handlers / Validators     | `<Request>Handler` / `<Request>Validator`      | `CompleteOccurrenceCommandHandler`             |
| Eventos de domínio        | Passado + `DomainEvent`                        | `ChoreOccurrenceCompletedDomainEvent`          |
| Eventos de integração     | Passado + `IntegrationEvent`                   | `ChoreOccurrenceCompletedIntegrationEvent`     |
| Códigos de erro (`Error`) | `<Module>.<Aggregate>.<Reason>`                | `Chores.Occurrence.AlreadyCompleted`           |
| Métodos assíncronos       | Sufixo `Async` + `CancellationToken` final     | `GetByIdAsync(ChoreId id, CancellationToken)`  |
| Testes                    | `<Method>_When<Condition>_<ExpectedResult>`    | `Complete_WhenAlreadyCompleted_ReturnsError`   |

- **Tempo**: `DateTime` é proibido para instantes. Use sempre `DateTimeOffset` em UTC obtido via `TimeProvider`. Para datas civis sem hora (ex.: vencimento), use `DateOnly`.
- **Fluxo de negócio**: proibido usar `throw` para validação ou regra de negócio; retorne `Result` / `Result<T>` mapeado para **ProblemDetails (RFC 9457)**.

### API REST e contratos JSON

- **Rotas**: base `/api/v1`, recursos no **plural** em `kebab-case`: `/api/v1/households/{householdId}/chore-occurrences/{occurrenceId}/likes`.
- **Ações de domínio**: sub-recursos verbais explícitos com `POST` quando não forem simples CRUD: `POST .../chore-occurrences/{occurrenceId}/complete`.
- **Propriedades JSON**: `camelCase`; enums serializados como `string` (nunca inteiros mágicos); datas em ISO 8601 UTC (`2026-11-28T14:30:00Z`); valores monetários sempre acompanhados da moeda ISO 4217 (`amount` + `currency: "BRL"`).
- **Endpoints internos agendados**: prefixo `/internal/...` (ex.: `POST /internal/outbox/process`), ocultos do OpenAPI público (`ExcludeFromDescription()`) e autenticados via OIDC.

### Front-end (Expo / TypeScript)

| Elemento              | Padrão                                                        | Exemplo                                          |
| --------------------- | ------------------------------------------------------------- | ------------------------------------------------ |
| Componentes           | `PascalCase.tsx`, exportação nomeada                          | `ChoreCard.tsx` (`export function ChoreCard`)    |
| Rotas Expo Router     | `kebab-case.tsx` em `apps/app/app/`, finas (`export default`) | `app/(auth)/forgot-password.tsx`                 |
| Hooks / Stores        | `use<Name>.ts` / `use<Name>Store.ts`                          | `useLikeOccurrence.ts`, `useSessionStore.ts`     |
| Schemas Zod           | `<name>Schema.ts`                                             | `signInSchema.ts`                                |
| Chaves TanStack Query | Objeto `<feature>Keys` hierárquico                            | `choreKeys.occurrences(householdId)`             |
| Isolamento plataforma | Sufixos `.web.ts(x)` e `.native.ts(x)`                        | `tokenStorage.web.ts` / `tokenStorage.native.ts` |

## 5. Padrões de banco de dados e nomeação de colunas (PostgreSQL / Neon)

Todo mapeamento EF Core usa `UseSnakeCaseNamingConvention()` + configurações explícitas em `IEntityTypeConfiguration<T>`.

| Objeto / Conceito          | Convenção obrigatória                                                                                  | Exemplo                                                                |
| -------------------------- | ------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------- |
| **Schema**                 | Um schema por módulo em `snake_case`; proibido usar `public` ou fazer `JOIN`/FK entre schemas          | `identity`, `households`, `chores`, `finance`                          |
| **Tabela**                 | `snake_case` no **plural**, sem repetir o nome do schema quando redundante                             | `users`, `chores`, `chore_occurrences`, `outbox_messages`              |
| **Chave primária**         | Sempre `id` (`uuid not null`), gerado na aplicação com **UUID v7** (`Guid.CreateVersion7()`)           | `id`                                                                   |
| **Coluna de tenant**       | Sempre `household_id` (`uuid not null`) em toda tabela de negócio                                      | `household_id`                                                         |
| **Chaves estrangeiras**    | `<entidade_singular>_id` (`uuid`). Entre módulos diferentes: apenas coluna `uuid` indexada, **sem FK** | `chore_id`, `assignee_member_id`, `author_user_id`                     |
| **Timestamps (instantes)** | Sufixo `_at`, tipo `timestamptz` (`timestamp with time zone`), sempre gravado em **UTC**               | `created_at`, `updated_at`, `deleted_at`, `completed_at`, `expires_at` |
| **Datas sem hora**         | Sufixo `_date`, tipo `date` (`DateOnly`)                                                               | `due_date`, `reference_date`, `occurrence_date`                        |
| **Booleanos**              | Prefixo `is_`, `has_`, `can_` ou `allow_`, tipo `boolean not null`                                     | `is_active`, `is_pinned`, `allow_member_invites`                       |
| **Valores monetários**     | `<contexto>_amount numeric(18,2) not null` + `currency char(3) not null` (proibido `float`/`double`)   | `total_amount`, `share_amount`, `currency`                             |
| **Enums / Status**         | Tipo `varchar(50)` ou `text` via conversão string (proibido persistir enum como `int`)                 | `status` (`'Pending'`, `'Completed'`)                                  |
| **Auditoria padrão**       | `created_at`, `created_by`, `updated_at`, `updated_by` (`IAuditableEntity`)                            | Preenchidos por `AuditableEntityInterceptor`                           |
| **Soft delete**            | `deleted_at timestamptz null` (`ISoftDeletable`) + _global query filter_ `deleted_at IS NULL`          | `deleted_at`                                                           |
| **Concorrência**           | Coluna de sistema `xmin` do PostgreSQL (`Property<uint>("xmin").IsRowVersion()`) em agregados mutáveis | `xmin`                                                                 |

### Índices, constraints e migrations seguras

1. **Nomes de constraints e índices**:
   - Primary Key: `pk_<tabela>`
   - Foreign Key (intra-schema): `fk_<tabela>_<tabela_ref>_<coluna>`
   - Unique Index / Constraint: `uq_<tabela>_<colunas>` — **atenção**: em tabelas com soft delete (`deleted_at`), índices únicos de negócio devem usar filtro parcial `WHERE deleted_at IS NULL` para não bloquear recriação futura.
   - Index de consulta: `ix_<tabela>_<colunas>` — em tabelas multi-tenant, **`household_id` deve ser a primeira coluna** dos índices compostos (`ix_chore_occurrences_household_id_due_date`).
   - Check Constraint: `ck_<tabela>_<regra>` (ex.: `ck_transactions_amount_positive`).
2. **Governança de migrations**:
   - Cada módulo tem seu `<Module>DbContext` e histórico isolado (`<schema>.__ef_migrations_history`).
   - **Proibido** editar ou apagar uma migration já mergeada na `main` — crie sempre uma nova migration corretiva.
   - **Proibido** chamar `Database.Migrate()` no startup da API. Migrations são aplicadas exclusivamente no pipeline de deploy usando a connection string **direta** do Neon (enquanto a API usa a connection string **pooled**).
   - Mudanças destrutivas de schema em produção exigem estratégia **Expand → Migrate → Contract** em deploys separados (garantindo zero downtime durante o rollout de revisões no Cloud Run) e criação prévia de branch de backup no Neon.

## 6. Padrões de infraestrutura e ambientes

| Recurso                  | Convenção de nomes / configuração                                                                                   | Região / Escopo                  |
| ------------------------ | ------------------------------------------------------------------------------------------------------------------- | -------------------------------- |
| **Ambientes**            | `dev` (local), `prev` (preview por PR), `prod` (produção)                                                           | —                                |
| **Google Cloud Run**     | Serviço `nosu-api-<env>` (ex.: `nosu-api-prod`), `min-instances=0`, porta `8080`                                    | `southamerica-east1` (São Paulo) |
| **Artifact Registry**    | `southamerica-east1-docker.pkg.dev/<gcp-project>/nosu/api:<git-sha>` (tag imutável; nunca usar `:latest` em deploy) | `southamerica-east1`             |
| **GCP Secret Manager**   | `nosu-<env>-<secret-kebab>` (ex.: `nosu-prod-db-url`, `nosu-prod-jwt-signing-key`)                                  | Replicação regional / automática |
| **Cloud Scheduler**      | `nosu-<env>-<job-kebab>` (ex.: `nosu-prod-outbox-process`), chamada HTTP com OIDC                                   | `southamerica-east1`             |
| **Neon Postgres**        | Projeto `nosu`; branches `main` (prod), `dev` (local) e `preview/pr-<numero>` (CI)                                  | AWS `sa-east-1` (São Paulo)      |
| **Vercel**               | Projeto `nosu-app`; rewrite `/api/:path*` → Cloud Run (cookies first-party)                                         | Edge global / gru1               |
| **GitHub Actions → GCP** | Autenticação via **Workload Identity Federation** (proibido JSON key estática)                                      | CI/CD                            |

- **Escala a zero no Cloud Run**: nunca dependa de estado local em memória entre requisições, disco local ou `BackgroundService` para tarefas agendadas/filas. Toda execução assíncrona crítica usa **Transactional Outbox** no banco + gatilho do Cloud Scheduler.

## 7. Controle de produção, segurança e observabilidade (Boas práticas)

1. **Observabilidade e correlação**
   - Toda requisição propaga `X-Correlation-Id` e `traceId` (OpenTelemetry). Logs em produção saem em **JSON estruturado** (Serilog) no stdout para ingestão automática pelo Cloud Logging.
   - Use `[LoggerMessage]` (source-generated logging) no back-end para alta performance e tipagem dos parâmetros estruturados.
2. **Privacidade, LGPD e redação de logs**
   - **Proibido logar**: senhas, hashes, tokens JWT/refresh, códigos de convite ou recuperação, cabeçalhos `Authorization`/`Cookie`, connection strings ou payloads brutos de autenticação.
   - Respostas `5xx` nunca expõem `Exception.Message` interna, stack trace ou detalhes SQL ao cliente — apenas `ProblemDetails` genérico com `traceId`.
3. **Confiabilidade, paginação e resiliência**
   - **Paginação obrigatória**: nenhum endpoint retorna coleções ilimitadas. Aplique limite máximo explícito (ex.: `limit` padrão `20`, máximo `100`); use cursor para feeds/históricos e offset apenas para tabelas pequenas administrativas.
   - **Queries de leitura**: sempre com `.AsNoTracking()`, projeção direta (`.Select(...)`) para DTOs e índice compatível. Evite N+1.
   - **Idempotência**: consumidores de eventos (`inbox_messages`), jobs `/internal/*` e ações sensíveis (pagamentos, conclusão de ocorrências) devem ser seguros contra reexecução.
   - **Chamadas externas** (e-mail Resend, Web Push/FCM): sempre com timeout, retry com _jitter_ e circuit breaker (`Microsoft.Extensions.Http.Resilience`).
4. **Segurança da aplicação**
   - _Fail-closed_: autenticação exigida por política de fallback global; `.AllowAnonymous()` apenas em rotas explicitamente públicas (`/health`, `/api/v1/status`, login/cadastro/recuperação).
   - Rate limiting obrigatório em endpoints de autenticação, envio de e-mail/convite e escrita intensiva.
   - No front-end: access token **somente em memória** (Zustand); refresh token em cookie `httpOnly; Secure; SameSite=Strict` na web e `expo-secure-store` no nativo. Proibido `localStorage`/`sessionStorage` para tokens ou dados sensíveis.

## 8. Fluxo de implementação e checklist de PR (Definition of Done)

1. Leia o módulo em `docs/product/modules/` e identifique os códigos `XXX-nn` e `RN-XXX-nn`.
2. Crie a branch `feat/<slug>` a partir da `main` atualizada (skill `new-feature`).
3. Se aprofundar o escopo, **atualize primeiro a documentação do módulo** (e crie ADR com `new-adr` se houver decisão arquitetural nova).
4. Implemente respeitando todas as regras acima (consultando o **Context7** via skill `context7-docs` para confirmar APIs na versão exata das bibliotecas da stack) e valide o checklist antes do PR:
   - [ ] Compilação limpa sem avisos (`dotnet build`, `pnpm -r run typecheck`, `pnpm -r run lint`).
   - [ ] Formatação verificada (`dotnet format --verify-no-changes`, `pnpm run format:check`).
   - [ ] Testes unitários para toda regra `RN-*`, testes de arquitetura (`Nosu.ArchitectureTests`) e testes de integração de isolamento entre residências (`404` cruzado).
   - [ ] Se alterou endpoints/DTOs: `apps/api/openapi/v1.json` exportado e `@nosu/api-client` regenerado no mesmo PR.
   - [ ] Se adicionou tabelas/colunas: nomes em `snake_case` conforme Seção 5, `household_id` indexado à esquerda, soft delete considerado em constraints únicas e migration compatível com zero-downtime.
   - [ ] Nenhum segredo, dado sensível em log ou texto de UI fora do `i18n` (`pt-BR`).
5. Referencie os códigos de requisito na descrição do PR (ex.: `Implementa TASK-01, RN-TASK-02`).

## 9. Comandos úteis

```powershell
pnpm install                                        # dependências JS + git hooks (Lefthook)
pnpm check:branch                                   # valida o nome da branch atual
pnpm run format:check                               # verifica formatação Prettier
pnpm -r run lint                                    # lint em todos os pacotes TS/Expo
pnpm -r run typecheck                               # checagem estrita de tipos TS
pnpm -r run test                                    # testes do cliente de API e front-end
pnpm -r run build                                   # build dos pacotes + export web (dist/)
pnpm --filter @nosu/api-client run generate         # regenera tipos TS a partir do OpenAPI
dotnet build apps/api/Nosu.slnx                     # compila o back-end .NET 10
dotnet test --solution apps/api/Nosu.slnx           # executa todos os testes do back-end
dotnet format apps/api/Nosu.slnx --verify-no-changes # verifica estilo C# / .editorconfig
```

## 10. Quando estiver em dúvida

- Ambiguidade de produto → consulte "Questões em aberto" do módulo; se não houver resposta, **pergunte ao usuário** em vez de assumir.
- Conflito entre código e documentação → a documentação de produto vence para regras de negócio; sinalize a divergência imediatamente.
- Dúvida de sintaxe ou API de biblioteca externa → consulte o **Context7** seguindo `.agents/skills/context7-docs/SKILL.md` (nunca deixe exemplos externos sobreporem as regras deste `AGENTS.md`).
