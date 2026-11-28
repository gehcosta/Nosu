# ADR-0005 — Expo + React Native Web no front-end

- **Status:** Aceito
- **Data:** 2026-11-10

## Contexto

O produto começa como web responsivo (hospedado na Vercel), mas deve virar app Android/iOS sem reescrita.

## Decisão

Usar **Expo** com **Expo Router** e **React Native Web**. A web é publicada como export estático na Vercel; os apps nativos serão gerados com **EAS Build** a partir do mesmo código.

## Alternativas consideradas

| Alternativa                         | Prós                  | Contras                                               |
| ----------------------------------- | --------------------- | ----------------------------------------------------- |
| Next.js agora + React Native depois | Melhor SEO/SSR na web | Duas bases de UI; reescrita na migração               |
| Flutter                             | Multiplataforma       | Ecossistema diferente do TypeScript; web menos madura |
| PWA puro                            | Simples               | Limitações em iOS (push, integração)                  |

## Consequências

- Uma base de código para web, Android e iOS.
- SEO limitado (aceitável: app autenticado; landing page pode ser separada no futuro).
- Componentes devem usar primitivas RN; APIs específicas isoladas em `.web.tsx`/`.native.tsx`.
