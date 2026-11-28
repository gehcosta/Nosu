# ADR-0003 — Clean Architecture por módulo

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

Queremos regras de negócio testáveis e independentes de frameworks, facilitando evolução e migração de infraestrutura.

## Decisão

Cada módulo segue Clean Architecture com os projetos `Domain`, `Application`, `Infrastructure`, `Presentation` e, quando necessário, `Contracts`. Casos de uso seguem CQRS leve com a biblioteca **Mediator** (source generator, licença MIT) e o **Result pattern** para erros de negócio.

## Alternativas consideradas

| Alternativa                 | Prós           | Contras                                            |
| --------------------------- | -------------- | -------------------------------------------------- |
| MediatR                     | Popular        | Licença comercial a partir da v13                  |
| Vertical slices sem camadas | Menos projetos | Menor proteção do domínio contra detalhes técnicos |

## Consequências

- Mais projetos por módulo (compensado pela clareza e testes de arquitetura).
- Domínio testável com testes unitários puros.
- Detalhes em `docs/architecture/backend.md`.
