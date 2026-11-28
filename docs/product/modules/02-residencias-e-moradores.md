# 02 — Residências e moradores (`HOME`)

| Item            | Valor        |
| --------------- | ------------ |
| Fase            | 1 (MVP)      |
| Módulo back-end | `Households` |
| Status          | Proposto     |

## Objetivo

Estruturar as residências, seus membros, papéis e convites, garantindo que cada residência seja um espaço isolado com seus próprios dados e configurações.

## Escopo

**Inclui:** criar/editar/arquivar residência, configurações (nome, foto, fuso, moeda, módulos habilitados, permissões de membros), convites por link/código e por e-mail, aceitar/recusar convite, listar membros, alterar papel, remover membro, sair da residência, troca de residência ativa.
**Não inclui (por ora):** transferência de dados entre residências, residências públicas.

## Entidades principais

`Household`, `HouseholdSettings`, `Membership` (com `HouseholdRole`), `Invitation`.

## Requisitos funcionais

| Código  | Requisito                                                                  | Fase |
| ------- | -------------------------------------------------------------------------- | ---- |
| HOME-01 | O usuário pode criar uma residência e torna-se seu administrador.          | 1    |
| HOME-02 | O administrador pode editar nome, foto e descrição da residência.          | 1    |
| HOME-03 | O administrador pode configurar fuso horário, moeda e módulos habilitados. | 1    |
| HOME-04 | O administrador pode arquivar a residência.                                | 1    |
| HOME-05 | Um membro autorizado pode gerar convite por link/código com validade.      | 1    |
| HOME-06 | Um membro autorizado pode convidar por e-mail.                             | 1    |
| HOME-07 | O usuário convidado pode aceitar ou recusar o convite.                     | 1    |
| HOME-08 | Todos os membros podem ver a lista de moradores e seus papéis.             | 1    |
| HOME-09 | O administrador pode promover/rebaixar membros.                            | 1    |
| HOME-10 | O administrador pode remover um membro.                                    | 1    |
| HOME-11 | O membro pode sair da residência.                                          | 1    |
| HOME-12 | O administrador pode revogar convites pendentes.                           | 1    |
| HOME-13 | O usuário pode participar de mais de uma residência e alternar entre elas. | 2    |

## Regras de negócio

- **RN-HOME-01** — Toda residência tem ao menos **um administrador**.
- **RN-HOME-02** — Quem cria a residência torna-se administrador automaticamente.
- **RN-HOME-03** — O último administrador não pode sair nem ser rebaixado sem antes promover outro membro. Se for o único membro, sair arquiva a residência.
- **RN-HOME-04** — Convites expiram em **7 dias** (padrão) e podem ser revogados. Um convite por e-mail só pode ser aceito pelo usuário com aquele e-mail.
- **RN-HOME-05** — Um usuário não pode ter duas associações ativas na mesma residência.
- **RN-HOME-06** — Ao remover/sair um membro, suas ocorrências de tarefas **futuras** ficam sem responsável e são sinalizadas ao administrador; o histórico é preservado.
- **RN-HOME-07** — Dados de uma residência são acessíveis somente por seus membros ativos (ver `RN-PERM-01`).
- **RN-HOME-08** — Residência arquivada fica somente leitura por 30 dias e depois é elegível para exclusão definitiva.
- **RN-HOME-09** — Limite inicial de **20 membros** por residência.

## Questões em aberto

- MVP: um usuário em **uma** residência por vez (modelo já suporta N; HOME-13 libera na Fase 2)? Proposta: sim.
- Membros podem convidar por padrão? Proposta: sim, desativável pelo administrador.

## Detalhamento

_A preencher ao iniciar `feat/households-core` e `feat/households-invitations`._
