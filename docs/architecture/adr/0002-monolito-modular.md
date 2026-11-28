# ADR-0002 — Monólito modular no back-end

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

O Nōsu tem vários domínios (tarefas, financeiro, agenda, compras…) que serão construídos em fases, por uma equipe pequena, com orçamento enxuto e hospedagem em Cloud Run.

## Decisão

Adotar um **monólito modular**: uma única aplicação ASP.NET Core, dividida em módulos com fronteiras explícitas (projetos separados, schema de banco próprio, comunicação apenas via `Contracts`).

## Alternativas consideradas

| Alternativa               | Prós                        | Contras                                                                          |
| ------------------------- | --------------------------- | -------------------------------------------------------------------------------- |
| Microsserviços            | Escala/deploy independentes | Complexidade operacional, custo, consistência distribuída — desnecessários agora |
| Monólito em camadas único | Simples no início           | Acoplamento entre domínios cresce rápido                                         |

## Consequências

- Deploy e operação simples (um serviço Cloud Run, um banco).
- Módulos podem ser extraídos para serviços no futuro, se necessário, pois já se comunicam por contratos e eventos.
- Exige disciplina: regras de dependência verificadas por testes de arquitetura.
