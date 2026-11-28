# 03 — Requisitos gerais e não funcionais

## Requisitos gerais do sistema

| Área           | Requisito                                     | Módulo de referência                             |
| -------------- | --------------------------------------------- | ------------------------------------------------ |
| Autenticação   | Cadastro, login e recuperação de senha        | [AUTH](modules/01-identidade-e-acesso.md)        |
| Residências    | Criar, editar e administrar residências       | [HOME](modules/02-residencias-e-moradores.md)    |
| Convites       | Convidar moradores para participar            | [HOME](modules/02-residencias-e-moradores.md)    |
| Permissões     | Controlar acesso às funcionalidades           | [Perfis](02-perfis-e-permissoes.md)              |
| Notificações   | Alertas de tarefas, comentários e vencimentos | [NOTIF](modules/11-notificacoes-e-atividades.md) |
| Histórico      | Registrar atividades relevantes               | [ACT](modules/11-notificacoes-e-atividades.md)   |
| Responsividade | Compatibilidade com desktop, tablet e celular | RNF-01                                           |
| Segurança      | Isolamento dos dados entre residências        | RNF-05                                           |

## Requisitos não funcionais

| Código | Categoria           | Requisito                                                                                                                                     |
| ------ | ------------------- | --------------------------------------------------------------------------------------------------------------------------------------------- |
| RNF-01 | Usabilidade         | Interface **mobile-first**, responsiva (≥ 320 px), utilizável com uma mão; layouts adaptados para tablet e desktop.                           |
| RNF-02 | Usabilidade         | Ações frequentes (concluir tarefa, curtir, adicionar item de compra) em no máximo **2 toques** a partir da tela do módulo.                    |
| RNF-03 | Acessibilidade      | Seguir WCAG 2.2 nível AA: contraste, rótulos acessíveis, foco visível, alvos de toque ≥ 44 px.                                                |
| RNF-04 | Internacionalização | Textos externalizados (i18n). Idioma inicial **pt-BR**; moeda padrão **BRL**; fuso padrão **America/Sao_Paulo**, configurável por residência. |
| RNF-05 | Segurança           | Isolamento total entre residências (multi-tenant por `HouseholdId`), validado em testes automatizados.                                        |
| RNF-06 | Segurança           | Senhas com hash forte; autenticação via JWT de curta duração + refresh token rotativo. Detalhes em `architecture/security.md`.                |
| RNF-07 | Segurança           | Tráfego somente HTTPS; proteção contra OWASP Top 10; rate limiting em endpoints de autenticação.                                              |
| RNF-08 | Privacidade         | Conformidade com a **LGPD**: consentimento, exportação e exclusão de dados pessoais a pedido do titular.                                      |
| RNF-09 | Desempenho          | P95 de leitura da API < 300 ms (excluindo cold start); First Contentful Paint < 2 s em 4G.                                                    |
| RNF-10 | Disponibilidade     | Meta de 99,5% mensal na fase inicial; cold start do Cloud Run aceitável.                                                                      |
| RNF-11 | Observabilidade     | Logs estruturados (JSON) com correlação por requisição; traces OpenTelemetry; health check `/health`.                                         |
| RNF-12 | Manutenibilidade    | Clean Architecture e monólito modular com regras de dependência verificadas por testes de arquitetura.                                        |
| RNF-13 | Qualidade           | Cobertura mínima de testes de **80% no Domain e Application**; CI obrigatório verde para merge.                                               |
| RNF-14 | Portabilidade       | Back-end conteinerizado e sem dependência rígida de serviços proprietários — migrável para VPS ou AWS.                                        |
| RNF-15 | Portabilidade       | Front-end com código único para web, Android e iOS.                                                                                           |
| RNF-16 | Auditoria           | Entidades de negócio registram `CreatedAt/By` e `UpdatedAt/By`; exclusões relevantes são lógicas (soft delete).                               |
| RNF-17 | Dados               | Datas armazenadas em **UTC**; valores monetários em `numeric(18,2)` com moeda explícita.                                                      |
| RNF-18 | API                 | REST versionada (`/api/v1`), erros no formato **ProblemDetails (RFC 9457)**, contrato documentado em OpenAPI.                                 |
| RNF-19 | Offline (futuro)    | Leitura em cache das telas principais e fila de ações offline nos apps nativos.                                                               |
