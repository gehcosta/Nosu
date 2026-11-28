# 09 — Pendências e lembretes (`REM`)

| Item            | Valor       |
| --------------- | ----------- |
| Fase            | 3           |
| Módulo back-end | `Reminders` |
| Status          | Proposto    |

## Objetivo

Garantir que nada importante da casa seja esquecido: pendências avulsas, avisos para todos e lembretes com hora marcada.

## Escopo

**Inclui:** pendências, avisos importantes (mural), lembretes com data e horário, notificações, controle de pendentes e concluídos.

## Entidades principais

`PendingItem`, `Notice`, `Reminder`.

## Requisitos funcionais

| Código | Requisito                                                                         |
| ------ | --------------------------------------------------------------------------------- |
| REM-01 | Cadastrar pendência com título, descrição, responsável opcional e prazo opcional. |
| REM-02 | Marcar pendência como concluída e reabrir.                                        |
| REM-03 | Publicar aviso importante para todos os moradores, com fixação no topo.           |
| REM-04 | Criar lembrete com data e horário, para si ou para outros membros.                |
| REM-05 | Lembretes podem se repetir (diário, semanal, mensal).                             |
| REM-06 | Notificar os destinatários no horário do lembrete.                                |
| REM-07 | Listar pendentes e concluídos com filtros.                                        |

## Regras de negócio

- **RN-REM-01** — Avisos podem ter data de expiração; expirados saem do mural.
- **RN-REM-02** — Lembretes são disparados por agendamento externo (Cloud Scheduler), com tolerância de até 5 minutos.
- **RN-REM-03** — Leitura de aviso é registrada por membro ("visto por").

## Questões em aberto

- Diferença entre pendência e tarefa única é clara para o usuário? Avaliar unificação na UX.

## Detalhamento

_A preencher no início da Fase 3._
