# Sala Zênite (servidor do Modo Zênite)

Um Worker da Cloudflare com um Durable Object por mundo (`src/index.js`). Cada sala guarda, em ordem, as mudanças na proteção da base, nos baús da Pilha Rápida e na lista do Lixo automático, e repassa na hora para quem está nela, por WebSocket. O plano grátis da Cloudflare basta: a sala dorme entre as mensagens e o "ping" de 30 s é respondido sem acordá-la.

## Publicar

1. Conta grátis na Cloudflare: https://dash.cloudflare.com/sign-up
2. Nesta pasta: `npx wrangler login` (abre o navegador para autorizar) e depois `npx wrangler deploy`.
3. O endereço sai no fim, algo como `https://sala-zenite.<seu-nome>.workers.dev`. Ponha ele, com `wss://` no lugar de `https://`, em `DefaultServer` no `Plugins\Shared\Team\TeamSync.cs`, e gere a versão nova do mod.

Para atualizar o servidor depois, só o `npx wrangler deploy` de novo. As salas continuam.

## Testar sem a Cloudflare

`node teste/local.mjs 8799` roda a mesma lógica no PC, com o SQLite do Node. No `ZeniteMenu.ini` da pasta do jogo, na seção `[Time]`, a linha `Servidor=ws://localhost:8799` faz o mod usar essa sala local.

## Limites

Mensagem de até 64 KB, 4000 mudanças por sala (um jogador manda o estado inteiro quando passa de 150 num canal, e a sala esquece as antigas), 20 mensagens por segundo por conexão, e a sala some depois de 120 dias sem uso.
