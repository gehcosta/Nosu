# Padrões de código

## Gerais

- **Idioma:** identificadores, comentários de código e commits em **inglês**; documentação e textos de UI em **pt-BR** (via i18n).
- **SOLID, KISS, YAGNI**: construir o necessário para a fase atual, com fronteiras que permitam evoluir.
- **Nomes do domínio** conforme o [glossário](../product/01-glossario.md).
- Funções pequenas, com uma responsabilidade; evitar comentários que repetem o código — prefira nomes expressivos.
- Nenhum segredo, URL de produção ou dado pessoal hardcoded.
- Formatação automática (Prettier / `dotnet format`) — não discutir estilo em review.

## C# / .NET

- `Nullable` habilitado; `TreatWarningsAsErrors=true`; analyzers do .NET no nível recomendado.
- Namespaces _file-scoped_; um tipo público por arquivo; arquivo com o nome do tipo.
- `sealed` por padrão em classes que não foram projetadas para herança.
- `record` para DTOs, comandos, queries e eventos; `readonly record struct` para IDs fortemente tipados.
- Construtores primários para injeção de dependência.
- `async`/`await` de ponta a ponta, sempre com `CancellationToken`; sufixo `Async` em métodos assíncronos.
- Sem exceções para fluxo de negócio: retornar `Result`/`Result<T>` com `Error` (códigos como `Chores.Occurrence.AlreadyCompleted`).
- Exceções apenas para situações excepcionais (infraestrutura, bugs).
- `DateTime` proibido para instantes: usar `DateTimeOffset` (UTC) e `IClock`/`TimeProvider` para testabilidade.
- Sem lógica de negócio em endpoints, handlers "anêmicos" que só repassam ou em configurações do EF.
- `internal` para tudo que não precisa ser público fora do projeto.

### Nomenclatura

| Elemento             | Convenção                     | Exemplo                                    |
| -------------------- | ----------------------------- | ------------------------------------------ |
| Comando              | `<Verbo><Substantivo>Command` | `CompleteOccurrenceCommand`                |
| Query                | `Get<Substantivo>Query`       | `GetHouseholdDashboardQuery`               |
| Handler              | `<Nome>Handler`               | `CompleteOccurrenceCommandHandler`         |
| Evento de domínio    | Passado                       | `ChoreOccurrenceCompletedDomainEvent`      |
| Evento de integração | Passado + `IntegrationEvent`  | `ChoreOccurrenceCompletedIntegrationEvent` |
| Erros                | Classe estática por agregado  | `ChoreErrors.NotFound`                     |
| Interface            | Prefixo `I`                   | `IChoreRepository`                         |

## TypeScript / React Native

- `strict: true`, sem `any` (use `unknown` + validação).
- Componentes funcionais, nomeados em PascalCase, um componente principal por arquivo.
- Arquivos de componentes em PascalCase (`ChoreCard.tsx`); hooks em camelCase com prefixo `use` (`useLikeOccurrence.ts`).
- Props tipadas com `type`; exportações nomeadas (exceto rotas do Expo Router, que exigem `default`).
- Validação de entrada com Zod; tipos de API vindos do `api-client` gerado.
- Estilo com classes NativeWind; tokens do tema em vez de valores mágicos.
- Nenhuma string de UI fora dos arquivos de tradução.

## Revisão de código (checklist)

- [ ] Atende aos requisitos/regras referenciados e a documentação foi atualizada?
- [ ] Respeita as regras de dependência e o isolamento por residência?
- [ ] Tem testes adequados e passando?
- [ ] Erros tratados e mensagens amigáveis na UI?
- [ ] Acessível e responsivo?
- [ ] Sem segredos, logs sensíveis ou código morto?
