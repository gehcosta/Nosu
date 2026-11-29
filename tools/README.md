# Ferramentas MCP do Nōsu (`tools/`)

Servidor **Model Context Protocol (MCP)** em **.NET 10** voltado a fluxos de desenvolvimento, inspeção técnica e verificações automatizadas **E2E** do ecossistema Nōsu.

## Arquitetura e extensibilidade

```text
tools/
├── Nosu.Tools.slnx
├── Directory.Build.props
├── Directory.Packages.props
├── src/
│   └── Nosu.Tools.Mcp/
│       ├── Abstractions/IMcpToolModule.cs        # Contrato de registro modular por domínio de ferramenta
│       ├── Configuration/                        # Resolução segura de conexão PostgreSQL e opções
│       └── Tools/
│           └── Queryn/                           # Ferramenta SQL para queries e verificações E2E
└── tests/
    └── Nosu.Tools.Mcp.Tests/                     # Testes unitários e E2E do protocolo MCP (pipe + stdio)
```

O servidor `Nosu.Tools.Mcp` descobre automaticamente módulos que implementam `IMcpToolModule` e classes anotadas com `[McpServerToolType]`. Novas ferramentas planejadas para o mesmo servidor MCP (ex.: consulta de **logs** e **knowledge base**) devem ser adicionadas em `src/Nosu.Tools.Mcp/Tools/<NomeDaFerramenta>/`, mantendo isolamento de responsabilidades.

## Ferramenta disponível: `Queryn`

Executa consultas e verificações no PostgreSQL (Neon) durante fluxos E2E e diagnósticos locais.

### Regras de segurança e confirmação

| Categoria                                   | Exemplos                                                                                | Comportamento                                                                 |
| ------------------------------------------- | --------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------- |
| **Execução livre (`SAFE`)**                 | `SELECT`, `UPDATE`, `INSERT`, `SHOW`, `WITH` (sem exclusão/DDL), `EXPLAIN` de leitura   | Executa imediatamente e retorna os conjuntos de resultados e linhas afetadas. |
| **Exclusão (`DELETE`)**                     | `DELETE FROM ...`, CTEs com `DELETE`, `EXPLAIN ANALYZE DELETE ...`                      | Exige confirmação explícita de certeza antes de executar.                     |
| **Destrutivo (`DROP`)**                     | `DROP TABLE`, `DROP SCHEMA`, `DROP INDEX`                                               | Exige confirmação explícita de certeza antes de executar.                     |
| **Administrativo / DDL (`ADMINISTRATIVE`)** | `TRUNCATE`, `ALTER`, `CREATE`, `GRANT`, `REVOKE`, `VACUUM`, `DO`, `SET`, `DISCARD`, etc | Exige confirmação explícita de certeza antes de executar.                     |

Quando um comando exige confirmação:

1. **Clientes com suporte a MCP Elicitation**: o servidor solicita diretamente ao usuário a confirmação (`"Tem certeza que deseja executar este comando ...?"`) antes de prosseguir.
2. **Clientes sem MCP Elicitation (fluxo em duas etapas)**: a primeira chamada **não executa** o SQL e retorna `status: "confirmation_required"`, a pergunta de confirmação e um `confirmationToken` criptográfico de **uso único** (vinculado ao hash SHA-256 exato do SQL e com TTL de 5 minutos). Somente após aprovação explícita do usuário, a segunda chamada com `sql` + `confirmationToken` efetiva o comando.

## Configuração de banco de dados

A connection string base fica em `src/Nosu.Tools.Mcp/appsettings.json` (podendo ser sobrescrita via `appsettings.local.json`, `dotnet user-secrets` ou variável `ConnectionStrings__Nosu`) usando o placeholder `{senha}`:

```text
postgresql://neondb_owner:{senha}@ep-winter-scene-beio8fhx-pooler.c-9.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require
```

A senha real nunca é versionada: ela é lida em tempo de execução da variável de ambiente de processo ou de usuário **`POSTGRE_CONNSTRING_PASS`**.

## Integração com o agente (MCP)

O repositório já inclui o plugin de workspace em `.agents/plugins/nosu-mcp/mcp_config.json`, descoberto automaticamente pelo Antigravity:

```json
{
  "mcpServers": {
    "nosu-tools": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "tools/src/Nosu.Tools.Mcp/Nosu.Tools.Mcp.csproj",
        "--no-launch-profile"
      ]
    }
  }
}
```

## Comandos úteis

```powershell
dotnet build tools/Nosu.Tools.slnx
dotnet test --solution tools/Nosu.Tools.slnx
dotnet format tools/Nosu.Tools.slnx --verify-no-changes
```
