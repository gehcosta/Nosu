# packages/

Pacotes TypeScript compartilhados entre os apps do monorepo (pnpm workspaces).

| Pacote        | Nome               | Propósito                                                                                     | Criado em           |
| ------------- | ------------------ | --------------------------------------------------------------------------------------------- | ------------------- |
| `api-client/` | `@nosu/api-client` | Cliente HTTP e tipos **gerados** a partir do OpenAPI do back-end. Não editar o código gerado. | `feat/app-skeleton` |
| `ui/`         | `@nosu/ui`         | Design system multiplataforma (tokens, primitivas acessíveis).                                | `feat/app-skeleton` |
| `config/`     | `@nosu/config`     | Configurações compartilhadas: `tsconfig`, ESLint, Prettier.                                   | `feat/app-skeleton` |

Convenções:

- Escopo npm `@nosu/*`, `"private": true`.
- Consumidos via `workspace:*`.
