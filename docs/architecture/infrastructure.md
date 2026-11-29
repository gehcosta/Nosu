# Arquitetura — Infraestrutura e deploy

## Visão e convenção de nomes de recursos

Padrão geral de identificação na nuvem: `nosu-<componente>-<ambiente>` (`dev`, `prev`, `prod`), sempre em `kebab-case`.

| Componente      | Serviço                                      | Padrão de nome / artefato                                                    | Região                    |
| --------------- | -------------------------------------------- | ---------------------------------------------------------------------------- | ------------------------- |
| Front-end web   | **Vercel** (preview por PR + produção)       | Projeto `nosu-app`                                                           | Edge global / `gru1`      |
| Back-end        | **Google Cloud Run**                         | Serviço `nosu-api-<env>` (ex.: `nosu-api-prod`)                              | `southamerica-east1` (SP) |
| Imagens OCI     | **Artifact Registry**                        | `southamerica-east1-docker.pkg.dev/<project-id>/nosu/api:<git-sha>`          | `southamerica-east1` (SP) |
| Banco           | **Neon Postgres**                            | Projeto `nosu`; branches `main`, `dev`, `preview/pr-<n>`                     | AWS `sa-east-1` (SP)      |
| Segredos        | **Secret Manager** (GCP) · Env Vars (Vercel) | `nosu-<env>-<secret>` (ex.: `nosu-prod-db-url`, `nosu-prod-jwt-signing-key`) | —                         |
| Agendamentos    | **Cloud Scheduler** → `/internal/*` (OIDC)   | `nosu-<env>-<job>` (ex.: `nosu-prod-outbox-process`)                         | `southamerica-east1` (SP) |
| Observabilidade | **Cloud Logging** e **Cloud Trace** (OTel)   | Service name `nosu-api`                                                      | —                         |
| E-mail          | **Resend**                                   | Domínio verificado SPF/DKIM/DMARC                                            | —                         |
| Código e CI/CD  | **GitHub** + **GitHub Actions**              | Autenticação GCP via **Workload Identity Federation** (OIDC, sem chave JSON) | —                         |

## Build do container **sem Docker** (ADR-0008)

O ambiente não usa Docker. Opções suportadas:

1. **Recomendada — .NET SDK Container Publishing** (no GitHub Actions):
   ```bash
   dotnet publish apps/api/src/Nosu.Api -c Release \
     -t:PublishContainer \
     -p:ContainerRegistry=southamerica-east1-docker.pkg.dev \
     -p:ContainerRepository=<project-id>/nosu/api \
     -p:ContainerImageTag=<git-sha>
   ```
   O SDK gera e envia a imagem OCI diretamente ao Artifact Registry com tag imutável (`<git-sha>` — proibido implantar usando `:latest`).
2. **Alternativa — Cloud Build / buildpacks**: `gcloud run deploy nosu-api-prod --source apps/api`.

## Pipeline e governança de produção (planejado em `feat/ci-cd-pipeline`)

```mermaid
flowchart LR
    pr["Pull Request"] --> lint["Lint + commitlint<br/>+ nome da branch"]
    lint --> neon["Cria branch Neon<br/>preview/pr-n"]
    neon --> test["Build + testes<br/>(api e app)"]
    test --> vprev["Vercel Preview"]
    merge["Merge na main"] --> img["Publica imagem<br/>(PublishContainer :git-sha)"]
    img --> mig["Aplica efbundle<br/>(Neon main direto)"]
    mig --> run["Deploy Cloud Run<br/>+ health check"]
    merge --> vprod["Vercel Production"]
```

- Workflows filtrados por caminho (`apps/api/**`, `apps/app/**`, `packages/**`).
- Migrations executam como etapa explícita e idempotente (`efbundle` na connection string **direta** do Neon) antes da troca de tráfego da revisão do Cloud Run.
- Branch Neon do PR (`preview/pr-<n>`) é excluída automaticamente ao fechar o PR.

## Configuração do Cloud Run (inicial)

| Parâmetro            | Valor inicial                                                            |
| -------------------- | ------------------------------------------------------------------------ |
| CPU / memória        | 1 vCPU / 512 MiB                                                         |
| Porta                | `8080` (`ContainerPort=8080`)                                            |
| Instâncias mín./máx. | `0` / `3`                                                                |
| Concorrência         | `80`                                                                     |
| Probe de saúde       | `GET /health`                                                            |
| Variáveis e segredos | `ASPNETCORE_ENVIRONMENT=Production`; segredos montados do Secret Manager |

> Como `min-instances=0` permite escalar a zero, nenhum estado de sessão, cache crítico ou agendamento pode residir apenas em memória local da instância.

## Vercel

- Projeto apontando para `apps/app`, output `dist` gerado por `expo export -p web`.
- `apps/app/vercel.json` configura rewrite `/api/:path*` → URL do Cloud Run (mantendo cookies `httpOnly` _first-party_) e fallback SPA para `index.html`.

## Caminho de escala / migração

| Gatilho                 | Ação                                                                    |
| ----------------------- | ----------------------------------------------------------------------- |
| Cold start incomodando  | `min-instances=1` no Cloud Run                                          |
| Custo/limites da Vercel | Servir o export estático em VPS (Nginx/Caddy) ou AWS S3 + CloudFront    |
| Sair do GCP             | Mesma imagem OCI em VPS (Podman/systemd), AWS App Runner ou ECS Fargate |
| Banco                   | Neon pago ou AWS RDS Postgres (mesmo dialeto, migrations iguais)        |
