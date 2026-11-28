# 00 — Visão do produto

## Conceito

> **Nōsu.** Nossa casa. Nossa responsabilidade.
> Um espaço compartilhado para organizar, cuidar e construir uma vida melhor dentro de casa.
> **Organizar. Compartilhar. Cuidar.**

## Problema

Quem divide uma residência — casais, famílias, repúblicas, colegas de apartamento — administra a casa de forma fragmentada: tarefas combinadas de boca, contas em planilhas, compras em grupos de mensagem, reclamações que se perdem. O resultado é sobrecarga de alguns moradores, falta de transparência financeira e atrito na convivência.

## Proposta de valor

Centralizar em um único ambiente as **responsabilidades, finanças, compromissos, compras e necessidades da casa**, permitindo que **todos os membros participem ativamente** da administração.

O Nōsu **não é apenas um gerenciador de tarefas**: é uma plataforma de **colaboração** entre moradores, em que o esforço de cada um é visível e reconhecido.

## Objetivo principal

Tornar a administração da casa **mais organizada, transparente e colaborativa**, distribuindo responsabilidades e facilitando a comunicação entre os moradores.

## Público-alvo

| Persona                 | Contexto                             | Dor principal                                   |
| ----------------------- | ------------------------------------ | ----------------------------------------------- |
| **Casal**               | Divide moradia e despesas            | Divisão justa de tarefas e contas               |
| **Família**             | Pais e filhos (adolescentes/adultos) | Engajar todos nas tarefas, organizar agenda     |
| **República / colegas** | Moradores sem vínculo familiar       | Transparência de contas e regras de convivência |

## Princípios do produto

1. **Colaboração acima de controle** — o app estimula reconhecimento (curtidas, comentários), não fiscalização.
2. **Transparência** — todos os membros autorizados enxergam o que acontece na casa.
3. **Justiça na divisão** — tarefas e despesas distribuídas de forma clara e rastreável.
4. **Privacidade** — dados de uma residência nunca vazam para outra; despesas pessoais nunca se misturam às da casa.
5. **Simplicidade** — registrar algo deve levar segundos, no celular.
6. **Reconhecimento sem competição** — gamificação é opcional e não deve gerar ranking punitivo.

## Plataformas

- **Agora:** aplicação web responsiva (mobile-first), instalável como PWA.
- **Futuro:** apps nativos Android e iOS a partir do **mesmo código** (Expo/React Native).

## Módulos

| #   | Módulo                                                    | Fase                          |
| --- | --------------------------------------------------------- | ----------------------------- |
| —   | Identidade e acesso · Residências e moradores · Dashboard | 1                             |
| 1   | Tarefas domésticas (com curtidas e comentários)           | 1                             |
| 2   | Financeiro doméstico                                      | 2                             |
| 3   | Agenda compartilhada                                      | 3                             |
| 4   | Lista de compras                                          | 3                             |
| 5   | Reclamações e melhorias                                   | 3                             |
| 6   | Metas e objetivos                                         | 4                             |
| 7   | Pendências e lembretes                                    | 3                             |
| —   | Notificações e atividades                                 | transversal (evolui por fase) |

## Recurso especial — interação nas tarefas

As tarefas não são apenas registros: cada uma pode receber **curtidas e comentários** dos demais moradores. É o recurso que dá **personalidade** ao Nōsu e valida a proposta central: fazer os moradores realmente participarem da administração da casa. Detalhes em [03 — Tarefas domésticas](modules/03-tarefas-domesticas.md).

## Hipótese do MVP

> Se os moradores puderem distribuir tarefas e **reconhecer o trabalho uns dos outros** em um só lugar, eles participarão mais da administração da casa.

**Escopo do MVP:** autenticação, residências, convites, tarefas (com recorrência), curtidas, comentários e dashboard inicial.

**Métricas de validação sugeridas:**

- % de residências com ≥ 2 membros ativos na semana.
- Tarefas concluídas por residência/semana.
- % de tarefas concluídas que recebem ao menos uma interação.
- Retenção de 4 semanas.

## Fora de escopo (por ora)

- Integração bancária / Open Finance.
- Pagamentos dentro do app.
- Marketplace de serviços domésticos.
- Chat em tempo real genérico (a comunicação acontece no contexto de tarefas, reclamações etc.).
