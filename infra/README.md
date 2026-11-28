# infra/

Configurações de infraestrutura e deploy. Detalhes em [docs/architecture/infrastructure.md](../docs/architecture/infrastructure.md).

| Pasta (planejada) | Conteúdo                                                           |
| ----------------- | ------------------------------------------------------------------ |
| `cloud-run/`      | Definição do serviço (`service.yaml`), jobs do Cloud Scheduler     |
| `vercel/`         | Referência do `vercel.json` (o arquivo efetivo fica em `apps/app`) |
| `neon/`           | Scripts/notas de branches e migrations                             |
| `terraform/`      | IaC (futuro)                                                       |

Sem Docker: a imagem do back-end é gerada por `dotnet publish -t:PublishContainer` (ADR-0008).
