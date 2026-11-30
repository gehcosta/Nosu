# Arquitetura — Dados (Neon Postgres)

## Organização

- **Um banco** (`nosu`) no Neon, **um schema por módulo**: `identity`, `households`, `chores`, `activity`, `notifications`, `finance`, `calendar`, `shopping`, `issues`, `reminders`, `goals`.
- Cada módulo possui seu `DbContext` e suas migrations (`<schema>.__ef_migrations_history`); **nenhum módulo consulta tabelas de outro schema** nem usa `public`.
- Relações entre módulos são por **ID** (`uuid` indexado, sem `FOREIGN KEY` entre schemas), preservando a independência e permitindo futura extração de módulos.
- O schema **`identity`** é o único schema global de plataforma (sem `household_id`), pois contém credenciais, sessões, RBAC (`roles`, `permissions`, `role_permissions`, `user_roles`, `menu_items`) e trilha de auditoria de segurança (`security_events`) que antecedem o contexto de residência. Todos os demais schemas de negócio exigem `household_id`.

## Branches do Neon

| Branch Neon      | Uso                                               | Criação                                   |
| ---------------- | ------------------------------------------------- | ----------------------------------------- |
| `main`           | Produção                                          | Manual                                    |
| `dev`            | Desenvolvimento local e testes de integração      | Manual, a partir de `main`                |
| `preview/pr-<n>` | Testes de integração e preview isolado de cada PR | Automática no CI; excluída ao fechar o PR |

> Sem Docker: o desenvolvimento local conecta no branch `dev` do Neon (ou em um branch pessoal `dev-<nome>`).

## Convenções de modelagem e nomeação de colunas

| Item                    | Convenção obrigatória                                                                               | Exemplo                                                                 |
| ----------------------- | --------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------- |
| **Tabelas**             | `snake_case` no **plural** (via `EFCore.NamingConventions`)                                         | `users`, `households`, `chore_occurrences`                              |
| **Colunas**             | `snake_case`, sem prefixar o nome da tabela                                                         | `title`, `description` (nunca `chore_title`)                            |
| **Chave primária**      | `id uuid not null` — **UUID v7** gerado na aplicação (`Guid.CreateVersion7()`)                      | `id`                                                                    |
| **Tenant**              | `household_id uuid not null` em toda tabela de negócio                                              | `household_id`                                                          |
| **Chaves estrangeiras** | `<entidade_singular>_id uuid`                                                                       | `chore_id`, `assignee_member_id`, `created_by`                          |
| **Instantes (UTC)**     | Sufixo `_at`, tipo `timestamptz` (`DateTimeOffset` em UTC)                                          | `created_at`, `updated_at`, `deleted_at`, `completed_at`, `occurred_at` |
| **Datas sem hora**      | Sufixo `_date`, tipo `date` (`DateOnly`)                                                            | `due_date`, `reference_date`                                            |
| **Booleanos**           | Prefixo `is_`, `has_`, `can_` ou `allow_`, `boolean not null`                                       | `is_active`, `is_revoked`, `allow_member_invites`                       |
| **Dinheiro**            | `<contexto>_amount numeric(18,2) not null` + `currency char(3) not null` (ISO 4217)                 | `total_amount`, `currency` (`'BRL'`)                                    |
| **Enums**               | Persistidos como `varchar(50)` / `text` (legível, resiliente a reordenação; nunca `int`)            | `status`, `role`                                                        |
| **Auditoria**           | `created_at`, `created_by`, `updated_at`, `updated_by` (`IAuditableEntity`)                         | Preenchidos automaticamente no `SaveChangesAsync`                       |
| **Soft delete**         | `deleted_at timestamptz null` (`ISoftDeletable`) + _global query filter_ `deleted_at IS NULL`       | `deleted_at`                                                            |
| **Concorrência**        | Token otimista via coluna de sistema `xmin` do PostgreSQL (`Property<uint>("xmin").IsRowVersion()`) | `xmin`                                                                  |

## Índices e constraints

- **Nomenclatura**: `pk_<tabela>`, `fk_<tabela>_<tabela_ref>_<coluna>`, `uq_<tabela>_<colunas>`, `ix_<tabela>_<colunas>`, `ck_<tabela>_<regra>`.
- **Índices multi-tenant**: em tabelas escopadas por residência, índices compostos devem posicionar `household_id` à esquerda (ex.: `ix_chore_occurrences_household_id_due_date`).
- **Unicidade com soft delete**: toda constraint única de negócio em tabela com `deleted_at` deve ser índice parcial `WHERE deleted_at IS NULL`.

## Migrations e controle de produção

- Criadas por módulo: `dotnet ef migrations add <Name> --project src/Modules/<Module>/Nosu.Modules.<Module>.Infrastructure --startup-project src/Nosu.Api --context <Module>DbContext`.
- **Imutabilidade pós-merge**: nunca edite ou exclua uma migration já integrada na `main`; gere uma nova migration.
- **Execução controlada**: aplicadas **exclusivamente pelo pipeline CI/CD** (`efbundle` idempotente usando a connection string **direta**), nunca via `Database.Migrate()` no startup da API.
- **Zero-downtime (Expand → Migrate → Contract)**: alterações destrutivas (remover/renomear coluna, tornar coluna `NOT NULL`) são divididas em múltiplas entregas para manter compatibilidade com instâncias em execução no Cloud Run durante o deploy.

## Conexões e backup

- **API em execução (Cloud Run)**: connection string **pooled** do Neon (`-pooler`, PgBouncer), com `Maximum Pool Size` controlado por instância.
- **Migrations (CI/CD)**: connection string **direta** do Neon (sem pooler).
- **Região**: Neon em **AWS São Paulo (`sa-east-1`)** próximo ao Cloud Run em **`southamerica-east1`**.
- **Backup**: Point-in-time restore nativo do Neon + criação obrigatória de branch de snapshot antes de migrations sensíveis em produção.
