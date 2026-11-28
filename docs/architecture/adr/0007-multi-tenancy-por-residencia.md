# ADR-0007 — Multi-tenancy por residência (escopo na rota)

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

Requisito central: dados de uma residência não podem ser acessados por membros de outra. Um usuário poderá participar de mais de uma residência no futuro.

## Decisão

- Banco compartilhado com coluna `household_id` em toda entidade de negócio.
- A residência é informada **na rota** (`/api/v1/households/{householdId}/...`), não no JWT.
- Um filtro valida a associação ativa do usuário a cada requisição e popula `IHouseholdContext`.
- _Global query filters_ do EF Core aplicam `household_id` automaticamente.
- Acesso negado responde **404**.

## Alternativas consideradas

| Alternativa                 | Prós              | Contras                                                |
| --------------------------- | ----------------- | ------------------------------------------------------ |
| Residência no JWT           | Menos consultas   | Trocar residência exige novo token; revogação atrasada |
| Header `X-Household-Id`     | Rotas mais curtas | Menos explícito, pior para cache e logs                |
| Banco/schema por residência | Isolamento físico | Inviável operacionalmente nesse porte                  |

## Consequências

- Isolamento explícito e testável; troca de residência sem reautenticação.
- Uma consulta de associação por requisição (mitigada por cache curto em memória).
