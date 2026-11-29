# Plugin `nosu-context7`

Integra o servidor **Context7 MCP** (`https://mcp.context7.com/mcp` via _Streamable HTTP_) ao workspace do Nōsu, combinado com regras automáticas para que agentes de IA consultem documentação oficial na versão exata adotada pelo projeto.

## Como funciona

- **Descoberta automática**: por estar em `.agents/plugins/nosu-context7/`, o Antigravity carrega o servidor MCP `nosu-context7` e as regras em `rules/AGENTS.md` automaticamente ao abrir o repositório.
- **Mapeamento da stack**: a skill complementar `.agents/skills/context7-docs/SKILL.md` relaciona cada pacote de `.NET 10`, `Expo / React Native`, `OpenAPI` e infraestrutura do Nōsu às suas versões e restrições arquiteturais.

## Limites de taxa e plugin global (opcional)

O endpoint remoto sem chave opera na cota gratuita por IP do Context7. Caso atinja limites de requisição em uso intenso:

1. Instale o plugin oficial **Context7** pelo Marketplace do Antigravity (com suporte a autenticação/conta própria), **ou** gere uma chave gratuita em <https://context7.com/dashboard>.
2. Se instalar o plugin global do Context7 no seu ambiente local, você pode desativar apenas o `nosu-context7` na tela de _Customizations_ do Antigravity para evitar ferramentas duplicadas — a skill `context7-docs` do repositório continuará ativa normalmente.
