# ADR-0008 — Cloud Run com build de container sem Docker

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

O back-end será hospedado no Google Cloud Run, que executa imagens de container. Decidiu-se **não usar Docker** no ambiente de desenvolvimento.

## Decisão

- Gerar a imagem com o **.NET SDK Container Publishing** (`dotnet publish -t:PublishContainer`), que cria e envia imagens OCI ao Artifact Registry sem daemon Docker, executado no GitHub Actions.
- Alternativa suportada: `gcloud run deploy --source` (Cloud Build com buildpacks).
- Testes de integração usam branches do Neon em vez de Testcontainers.
- Tarefas periódicas via Cloud Scheduler chamando endpoints internos (Cloud Run escala a zero).

## Consequências

- Nenhum Dockerfile para manter no início; configuração da imagem via propriedades MSBuild (`ContainerBaseImage`, `ContainerPort`…).
- Imagem OCI padrão: roda também em VPS (Podman) ou AWS, preservando a portabilidade.
- Testes de integração dependem de rede e de credenciais Neon no CI.

