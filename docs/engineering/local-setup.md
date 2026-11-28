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

1. Crie o projeto **nosu** no Neon, região **AWS São Paulo (sa-east-1)**.
2. Crie o branch **`dev`** a partir de `main`.
3. Copie a connection string **pooled** do branch `dev`.
4. Configure no back-end (quando o esqueleto existir):
   ```powershell
   cd apps/api/src/Nosu.Api
   dotnet user-secrets set "ConnectionStrings:Nosu" "<connection-string-dev>"
   ```

## 4. Executar

```powershell
dotnet run --project apps/api/src/Nosu.Api   # API
pnpm --filter app dev                        # Front (Expo; tecla "w" abre a web)
```

## 5. Variáveis de ambiente

| Onde                                | Variável                 | Descrição                                   |
| ----------------------------------- | ------------------------ | ------------------------------------------- |
| API (user-secrets / Secret Manager) | `ConnectionStrings:Nosu` | Connection string Neon (pooled)             |
| API                                 | `Jwt:SigningKey`         | Chave de assinatura do JWT (≥ 256 bits)     |
| API                                 | `Email:ResendApiKey`     | Chave do provedor de e-mail                 |
| App (`apps/app/.env.local`)         | `EXPO_PUBLIC_API_URL`    | URL da API (local: `http://localhost:5000`) |

Modelos ficam em arquivos `.env.example` (versionados); valores reais nunca são commitados.
