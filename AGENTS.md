# AGENTS.md — Nōsu

Instruções para agentes de IA que trabalham neste repositório. Leia antes de qualquer alteração.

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

Regras específicas por app: `apps/api/AGENTS.md` e `apps/app/AGENTS.md`.

## 3. Regras invioláveis

1. **Idioma**
   - Código, identificadores, nomes de branch e **mensagens de commit: inglês**.
   - Documentação (`docs/`, READMEs, ADRs) e textos de UI: **pt-BR**.
   - Use o glossário para traduzir termos do domínio. Não invente sinônimos.
2. **Git**
   - Branches: apenas `main` e `feat/<slug-kebab-case>`. Nunca commitar direto na `main`.
   - Commits semânticos (Conventional Commits): `type(scope): subject` — minúsculas, imperativo, ≤ 100 caracteres.
   - Tipos: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
   - Commits pequenos e coesos; um assunto por commit.
3. **Arquitetura**
   - Back-end é um **monólito modular** com **Clean Architecture por módulo**. Respeite as dependências descritas em `docs/architecture/backend.md`.
   - Um módulo **nunca** referencia outro módulo diretamente — apenas seu projeto `Contracts`.
   - Regras de negócio vivem no **Domain**; orquestração no **Application**; detalhes técnicos no **Infrastructure**.
4. **Multi-tenancy (segurança)**
   - Todo dado de negócio pertence a uma **residência** (`HouseholdId`). Nenhuma consulta pode retornar dados de outra residência.
   - Toda rota de negócio é escopada: `/api/v1/households/{householdId}/...` e exige que o usuário seja membro.
5. **Contrato de API**
   - O OpenAPI gerado pelo back-end é a fonte do contrato. O front consome via `packages/api-client` (gerado — não editar à mão).
6. **Segredos**
   - Nunca commitar connection strings, chaves ou tokens. Use `dotnet user-secrets`, `.env.local` (ignorado) e Secret Manager/Vercel env.
7. **Sem Docker**
   - O ambiente local não usa Docker. Testes de integração usam um **branch do Neon**; imagens para o Cloud Run são geradas pelo SDK .NET (`PublishContainer`) ou pelo Cloud Build.

## 4. Como trabalhar uma implementação

1. Leia o arquivo do módulo em `docs/product/modules/` e os requisitos (`XXX-nn`) e regras (`RN-XXX-nn`) envolvidos.
2. Crie a branch `feat/<slug>` a partir de `main` atualizada (skill `new-feature`).
3. Se a implementação aprofundar o escopo, **atualize primeiro a documentação do módulo** (requisitos, regras, critérios de aceite).
4. Se tomar uma decisão arquitetural relevante, registre um ADR (skill `new-adr`).
5. Implemente com testes (ver `docs/engineering/testing.md`).
6. Referencie os códigos de requisito no PR (ex.: "Implementa TASK-01, TASK-02").

## 5. Comandos úteis

```powershell
pnpm install                     # dependências JS + git hooks
pnpm dev                         # sobe apps JS (turbo)
dotnet build apps/api/Nosu.slnx             # compila o back-end
dotnet test --solution apps/api/Nosu.slnx   # testes do back-end
pnpm check:branch                # valida o nome da branch atual
```

## 6. Quando estiver em dúvida

- Ambiguidade de produto → consulte "Questões em aberto" do módulo; se não houver resposta, **pergunte ao usuário** em vez de assumir.
- Conflito entre código e documentação → a documentação de produto vence para regras de negócio; sinalize a divergência.
