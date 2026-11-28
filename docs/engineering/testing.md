# Estratégia de testes

## Pirâmide

| Nível                       | O quê                                                                         | Ferramentas                                     | Onde roda                                |
| --------------------------- | ----------------------------------------------------------------------------- | ----------------------------------------------- | ---------------------------------------- |
| Unitário (back)             | Domain (agregados, value objects, regras) e Application (handlers com dublês) | xUnit v3, Shouldly, NSubstitute                 | Local e CI                               |
| Arquitetura                 | Regras de dependência entre camadas e módulos                                 | NetArchTest                                     | Local e CI                               |
| Integração (back)           | Endpoints + EF Core + Postgres real                                           | xUnit, `WebApplicationFactory`, **branch Neon** | CI (branch do PR) e local (branch `dev`) |
| Unitário/componente (front) | Hooks, componentes, schemas                                                   | Jest, React Native Testing Library              | Local e CI                               |
| E2E web                     | Fluxos críticos (login, criar tarefa, curtir)                                 | Playwright                                      | CI (contra preview)                      |
| E2E nativo (futuro)         | Fluxos críticos no app                                                        | Maestro                                         | CI (Fase 5)                              |

## Diretrizes

- **Toda regra de negócio (`RN-*`) tem ao menos um teste unitário** cujo nome a referencie quando útil.
- Padrão **Arrange / Act / Assert**; nome do teste descreve comportamento: `Complete_WhenAlreadyCompleted_ReturnsError`.
- Sem dependência de horário real: usar `FakeTimeProvider`.
- Testes de integração isolados: cada teste cria sua própria residência/usuário; nada depende de ordem.
- **Isolamento entre residências** tem testes de integração dedicados para cada endpoint de negócio (acesso cruzado → 404).
- Cobertura mínima: **80% em Domain e Application** (RNF-13). Cobertura não é meta absoluta — foco em comportamento.

## Banco nos testes (sem Docker)

- CI: o workflow cria o branch Neon `preview/pr-<n>`, aplica as migrations e exporta a connection string para os testes.
- Local: variável `ConnectionStrings__Nosu` apontando para o branch `dev` (ou `dev-<nome>`).
- Os testes de integração limpam seus dados (ou usam schemas temporários) para não poluir o branch.

## Comandos

```powershell
dotnet test --solution apps/api/Nosu.slnx                                         # todos os testes do back
dotnet test --solution apps/api/Nosu.slnx -- --filter-not-trait "Category=Integration" # sem banco
pnpm test                                                       # testes do front (turbo)
```
