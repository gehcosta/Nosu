# Setup local

> Ambiente **sem Docker**. O banco de desenvolvimento é um branch do Neon.

## 1. Pré-requisitos

| Ferramenta                       | Versão                     | Instalação (Windows)                     |
| -------------------------------- | -------------------------- | ---------------------------------------- |
| Git                              | ≥ 2.45                     | `winget install Git.Git`                 |
| Node.js                          | 26 (ver `.nvmrc`)          | `winget install OpenJS.NodeJS`           |
| pnpm                             | ≥ 10                       | `npm i -g pnpm`                          |
| .NET SDK                         | 10.0.x (ver `global.json`) | `winget install Microsoft.DotNet.SDK.10` |
| EF Core CLI                      | 10.x                       | `dotnet tool install --global dotnet-ef` |
| GitHub CLI (opcional)            | —                          | `winget install GitHub.cli`              |
| Google Cloud CLI (deploy manual) | —                          | `winget install Google.CloudSDK`         |

Editor recomendado: VS Code/Antigravity com extensões C# Dev Kit, ESLint, Prettier, Tailwind CSS IntelliSense, EditorConfig.

## 2. Clonar e instalar

```powershell
git clone https://github.com/<usuario>/nosu.git
cd nosu
pnpm install          # dependências JS + instala os git hooks (Lefthook)
```

## 3. Banco de dados (Neon)

1. Defina a senha do banco na variável de ambiente de usuário **`POSTGRE_CONNSTRING_PASS`**:
   ```powershell
   [Environment]::SetEnvironmentVariable("POSTGRE_CONNSTRING_PASS", "<sua-senha-neon>", "User")
   ```
2. Em desenvolvimento (`apps/api/src/Nosu.Api/appsettings.Development.json` e `tools/src/Nosu.Tools.Mcp/appsettings.json`), a connection string usa o placeholder `{senha}` (substituído automaticamente em memória por `POSTGRE_CONNSTRING_PASS`, com suporte a `sslmode=require` e `channel_binding=require`).
3. Caso queira apontar para um branch pessoal do Neon sem alterar arquivos versionados, sobrescreva via `user-secrets`:
   ```powershell
   cd apps/api/src/Nosu.Api
   dotnet user-secrets set "ConnectionStrings:Nosu" "postgresql://<user>:{senha}@<endpoint>-pooler.<regiao>.aws.neon.tech/<db>?sslmode=require&channel_binding=require"
   ```

## 4. Executar

```powershell
dotnet run --project apps/api/src/Nosu.Api          # API (/health e /health/ready)
pnpm --filter app dev                               # Front (Expo; tecla "w" abre a web)
dotnet test --solution tools/Nosu.Tools.slnx        # Valida o servidor MCP (ferramenta Queryn)
```

## 5. Variáveis de ambiente

| Onde                                  | Variável                  | Descrição                                                   |
| ------------------------------------- | ------------------------- | ----------------------------------------------------------- |
| Ambiente do usuário / processo        | `POSTGRE_CONNSTRING_PASS` | Senha do PostgreSQL injetada no placeholder `{senha}`       |
| API e MCP (`user-secrets` / ambiente) | `ConnectionStrings:Nosu`  | Connection string Neon (pooled, formato URI ou chave-valor) |
| API                                   | `Jwt:SigningKey`          | Chave de assinatura do JWT (≥ 256 bits)                     |
| API                                   | `Email:ResendApiKey`      | Chave do provedor de e-mail                                 |
| App (`apps/app/.env.local`)           | `EXPO_PUBLIC_API_URL`     | URL da API (local: `http://localhost:5000`)                 |

Modelos ficam em arquivos `.env.example` (versionados); valores reais nunca são commitados.

## 6. Assistentes de IA e servidores MCP

O repositório versiona plugins e skills em `.agents/` descobertos automaticamente pelo Antigravity:

| Recurso                                 | Função                                                                                                                    |
| --------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| `.agents/plugins/nosu-mcp`              | Sobe o servidor `.NET 10` `nosu-tools` (`Queryn`) para inspeção segura e validações E2E no PostgreSQL (Neon).             |
| `.agents/plugins/nosu-context7`         | Conecta ao **Context7 MCP** (`https://mcp.context7.com/mcp`) para consulta de documentação oficial atualizada das libs.   |
| `.agents/skills/context7-docs/SKILL.md` | Mapeia todas as tecnologias e versões do Nōsu para o Context7 e filtra exemplos externos contra as regras da arquitetura. |

## 6. Assistentes de IA e servidores MCP

O repositório versiona plugins e skills em `.agents/` descobertos automaticamente pelo Antigravity:

| Recurso                                 | Função                                                                                                                    |
| --------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| `.agents/plugins/nosu-mcp`              | Sobe o servidor `.NET 10` `nosu-tools` (`Queryn`) para inspeção segura e validações E2E no PostgreSQL (Neon).             |
| `.agents/plugins/nosu-context7`         | Conecta ao **Context7 MCP** (`https://mcp.context7.com/mcp`) para consulta de documentação oficial atualizada das libs.   |
| `.agents/skills/context7-docs/SKILL.md` | Mapeia todas as tecnologias e versões do Nōsu para o Context7 e filtra exemplos externos contra as regras da arquitetura. |
