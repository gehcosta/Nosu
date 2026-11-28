# Arquitetura — Dados (Neon Postgres)

## Organização

- **Um banco** (`nosu`) no Neon, **um schema por módulo**: `identity`, `households`, `chores`, `activity`, `notifications`, `finance`…
- Cada módulo possui seu `DbContext` e suas migrations; **nenhum módulo consulta tabelas de outro schema**.
- Relações entre módulos são por **ID** (sem foreign key entre schemas), preservando a independência dos módulos.

## Branches do Neon

| Branch Neon      | Uso                                                 | Criação                                   |
| ---------------- | --------------------------------------------------- | ----------------------------------------- |
| `main`           | Produção                                            | Manual                                    |
| `dev`            | Desenvolvimento local e testes de integração locais | Manual, a partir de `main`                |
| `preview/pr-<n>` | Testes de integração e preview de cada PR           | Automática no CI; excluída ao fechar o PR |

> Sem Docker: o desenvolvimento local conecta no branch `dev` do Neon (ou em um branch pessoal `dev-<nome>`).

## Convenções de modelagem

| Item           | Convenção                                                                   |
| -------------- | --------------------------------------------------------------------------- |
| Nomes          | `snake_case` para tabelas e colunas (via `EFCore.NamingConventions`)        |
| Chave primária | `id uuid` — **UUID v7** gerado na aplicação (`Guid.CreateVersion7()`)       |
| Tenant         | `household_id uuid not null` em toda tabela de negócio + índice             |
| Auditoria      | `created_at`, `created_by`, `updated_at`, `updated_by` (`timestamptz`, UTC) |
| Soft delete    | `deleted_at timestamptz null` + query filter                                |
| Concorrência   | Token otimista via `xmin` do Postgres                                       |
| Dinheiro       | `numeric(18,2)` + `currency char(3)`                                        |
| Enums          | Persistidos como `text` (legível, resiliente a reordenação)                 |
| Datas sem hora | `date` (ex.: vencimento)                                                    |

## Migrations

- Criadas por módulo: `dotnet ef migrations add <Nome> --project src/Modules/Chores/Nosu.Modules.Chores.Infrastructure --startup-project src/Nosu.Api --context ChoresDbContext`.
- Aplicadas **pelo pipeline** (bundle `efbundle` ou script idempotente), nunca no startup da API em produção.
- Toda migration é revisada no PR e testada no branch Neon do PR.

## Conexões

- Usar a connection string **pooled** do Neon (PgBouncer) na API; a **direta** para migrations.
- `Maximum Pool Size` moderado (Cloud Run pode criar várias instâncias).
- Região do Neon próxima do Cloud Run: **AWS São Paulo (sa-east-1)** ↔ Cloud Run **southamerica-east1**.

## Backup e retenção

- Point-in-time restore do Neon (janela conforme plano).
- Antes de migrations destrutivas: criar branch de backup no Neon.
