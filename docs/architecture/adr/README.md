# ADRs — Architecture Decision Records

Registro das decisões arquiteturais relevantes. Uma decisão aceita **não deve ser reaberta** sem um novo ADR que a substitua.

| ADR                                              | Título                                                                        | Status |
| ------------------------------------------------ | ----------------------------------------------------------------------------- | ------ |
| [0001](0001-registrar-decisoes-arquiteturais.md) | Registrar decisões arquiteturais                                              | Aceito |
| [0002](0002-monolito-modular.md)                 | Monólito modular no back-end                                                  | Aceito |
| [0003](0003-clean-architecture-por-modulo.md)    | Clean Architecture por módulo                                                 | Aceito |
| [0004](0004-neon-postgres.md)                    | Neon Postgres com schema por módulo                                           | Aceito |
| [0005](0005-expo-react-native-web.md)            | Expo + React Native Web no front-end                                          | Aceito |
| [0006](0006-autenticacao-identity-jwt.md)        | Autenticação própria com ASP.NET Core Identity + JWT                          | Aceito |
| [0007](0007-multi-tenancy-por-residencia.md)     | Multi-tenancy por residência (escopo na rota)                                 | Aceito |
| [0008](0008-cloud-run-sem-docker.md)             | Cloud Run com build de container sem Docker                                   | Aceito |
| [0009](0009-monorepo-e-convencoes-git.md)        | Monorepo e convenções Git                                                     | Aceito |
| [0010](0010-identity-core-argon2id-e-rbac.md)    | ASP.NET Core Identity Core sem `AspNet*`, Argon2id, revogação imediata e RBAC | Aceito |

## Como criar

1. Copie [`0000-template.md`](0000-template.md) para `NNNN-titulo-em-kebab-case.md` (próximo número livre).
2. Preencha contexto, decisão e consequências.
3. Adicione a linha nesta tabela.
4. Commit: `docs(kb): add adr-NNNN <titulo>`.

Status possíveis: `Proposto`, `Aceito`, `Substituído por ADR-NNNN`, `Descontinuado`.
