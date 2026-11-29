# Regras de uso do Context7 no Nōsu

1. **Quando consultar o Context7**
   - Sempre que implementar, atualizar, revisar ou depurar integrações com bibliotecas e frameworks externos da stack do Nōsu — especialmente pacotes com mudanças recentes de versão principal (`.NET 10`, `EF Core 10`, `Mediator 3`, `FluentValidation 12`, `xUnit v3`, `Expo SDK 58`, `React 19`, `React Native 0.88`, `Zod v4`, `TanStack Query v5`, `Zustand v5`, `NativeWind v4`, `Reanimated v4`, `Gesture Handler v3`, `date-fns v4`, `openapi-typescript v7`).
   - Antes de consultar em tarefas mais amplas, leia a skill `context7-docs` (`.agents/skills/context7-docs/SKILL.md`) para obter o mapeamento completo das bibliotecas e versões reais do monorepo.

2. **Como consultar com precisão (`resolve-library-id` → `query-docs`)**
   - Confirme primeiro a versão exata instalada em `apps/api/Directory.Packages.props`, `tools/Directory.Packages.props`, `apps/app/package.json` ou `packages/*/package.json`.
   - Faça perguntas atômicas (um único conceito técnico por chamada em `query-docs`) informando explicitamente a versão usada no projeto.

3. **Precedência inviolável da arquitetura do Nōsu**
   - A documentação retornada pelo Context7 serve apenas para sintaxe, APIs e boas práticas **da biblioteca** — ela **nunca** sobrepõe as regras do `AGENTS.md` e dos ADRs do Nōsu.
   - Ignore nos exemplos externos padrões proibidos neste repositório, tais como: `DateTime.UtcNow` direto (use `TimeProvider` + `DateTimeOffset`/`DateOnly`), exceções para fluxo de negócio (use `Result<T>` + `ProblemDetails`), `Database.Migrate()` no startup, schema `public` ou FKs entre módulos, `fetch` manual fora de `@nosu/api-client`, tags HTML diretas no app Expo, `localStorage` para tokens ou strings de UI sem `i18n` (`pt-BR`).
