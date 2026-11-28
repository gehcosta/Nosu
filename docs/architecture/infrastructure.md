# Arquitetura — Infraestrutura e deploy

## Visão

| Componente      | Serviço                                                   | Região                           |
| --------------- | --------------------------------------------------------- | -------------------------------- |
| Front-end web   | **Vercel** (deploy via integração GitHub; preview por PR) | Edge global                      |
| Back-end        | **Google Cloud Run**                                      | `southamerica-east1` (São Paulo) |
| Imagens         | **Artifact Registry**                                     | `southamerica-east1`             |
| Banco           | **Neon Postgres**                                         | AWS `sa-east-1` (São Paulo)      |
| Segredos        | **Secret Manager** (GCP) · Environment Variables (Vercel) | —                                |
| Agendamentos    | **Cloud Scheduler** → endpoints `/internal/*` (OIDC)      | `southamerica-east1`             |
| Observabilidade | Cloud Logging, Cloud Trace (via OpenTelemetry)            | —                                |
| E-mail          | Resend                                                    | —                                |
| Código e CI/CD  | **GitHub** + GitHub Actions                               | —                                |

## Build do container **sem Docker** (ADR-0008)

O ambiente não usa Docker. Opções suportadas:

1. **Recomendada — .NET SDK Container Publishing** (no GitHub Actions):
   ```bash
   dotnet publish src/Nosu.Api -c Release \
     -t:PublishContainer \
     -p:ContainerRegistry=southamerica-east1-docker.pkg.dev \
     -p:ContainerRepository=<project-id>/nosu/api \
     -p:ContainerImageTag=<git-sha>
   ```
   O SDK gera e envia a imagem OCI diretamente ao Artifact Registry, sem daemon Docker.
2. **Alternativa — Cloud Build / buildpacks**: `gcloud run deploy nosu-api --source apps/api`.

## Pipeline (planejado em `feat/ci-cd-pipeline`)

```mermaid
flowchart LR
    pr["Pull Request"] --> lint["Lint + commitlint<br/>+ nome da branch"]
    lint --> neon["Cria branch Neon<br/>preview/pr-n"]
    neon --> test["Build + testes<br/>(api e app)"]
    test --> vprev["Vercel Preview"]
    merge["Merge na main"] --> img["Publica imagem<br/>(PublishContainer)"]
    img --> mig["Aplica migrations<br/>(Neon main)"]
    mig --> run["Deploy Cloud Run"]
    merge --> vprod["Vercel Production"]
```

- Autenticação do GitHub Actions no GCP via **Workload Identity Federation** (sem chave JSON).
- Workflows filtrados por caminho (`apps/api/**`, `apps/app/**`, `packages/**`).
- Branch Neon do PR é excluída ao fechar o PR.

## Configuração do Cloud Run (inicial)

| Parâmetro            | Valor inicial                                                            |
| -------------------- | ------------------------------------------------------------------------ |
| CPU / memória        | 1 vCPU / 512 MiB                                                         |
| Instâncias mín./máx. | 0 / 3                                                                    |
| Concorrência         | 80                                                                       |
| Ingress              | Todos (protegido por auth na aplicação)                                  |
| Variáveis            | `ASPNETCORE_ENVIRONMENT=Production`; segredos montados do Secret Manager |

## Vercel

- Projeto apontando para `apps/app`, comando de build `pnpm turbo run build --filter=app` (export web do Expo), output `dist`.
- `vercel.json` com rewrite `/api/:path*` → URL do Cloud Run e fallback SPA.

## Caminho de escala / migração

| Gatilho                 | Ação                                                                    |
| ----------------------- | ----------------------------------------------------------------------- |
| Cold start incomodando  | `min-instances=1` no Cloud Run                                          |
| Custo/limites da Vercel | Servir o export estático em VPS (Nginx/Caddy) ou AWS S3 + CloudFront    |
| Sair do GCP             | Mesma imagem OCI em VPS (Podman/systemd), AWS App Runner ou ECS Fargate |
| Banco                   | Neon pago ou AWS RDS Postgres (mesmo dialeto, migrations iguais)        |
