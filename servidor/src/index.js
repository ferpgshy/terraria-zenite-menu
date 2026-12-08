// Servidor do Modo Zênite: uma sala por mundo do Terraria.
//
// Quem tem o Zênite e entra no Modo Zênite conecta por WebSocket na sala do mundo em que está. A sala guarda, em
// ordem, cada mudança ("op") que alguém fez na proteção da base (canal p), nos baús da Pilha Rápida (b) ou na lista
// do Lixo automático (l), e repassa na hora para os outros. Quem chega recebe tudo desde o começo. Quando uma lista
// fica grande, um jogador manda o estado inteiro (uma op que começa com "=") e a sala esquece o que veio antes.
//
// O servidor não entende o conteúdo das ops: só guarda, ordena e repassa. Quem aplica é o mod.

const CANAIS = new Set(['p', 'b', 'l']);
const MAIOR_OP = 64 * 1024;       // letras de uma op
const MAIS_OPS = 4000;            // ops guardadas numa sala
const MAIOR_NOME = 32;
const POR_SEGUNDO = 20;           // mensagens por segundo de uma conexão
const ESQUECER_EM = 120 * 24 * 3600 * 1000; // sala sem uso some depois de 120 dias
const SALA = /^[0-9a-f]{64}$/;

/** O que alguém tem ligado e que só o jogo dele mostraria: um objeto pequeno, ou nada. */
function aparencia(fx) {
  if (!fx || typeof fx !== 'object' || Array.isArray(fx)) return {};
  const texto = JSON.stringify(fx);
  return texto.length > 600 ? {} : fx;
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const partes = url.pathname.split('/').filter(Boolean);

    if (partes.length === 0)
      return new Response('Zênite: servidor do Modo Zênite. https://github.com/ferpgshy/terraria-zenite-menu\n',
        { headers: { 'content-type': 'text/plain; charset=utf-8' } });

    if (partes.length === 1 && partes[0] === 'versao')
      return Response.json({ protocolo: 2 });

    if (partes.length !== 2 || partes[0] !== 'sala' || !SALA.test(partes[1]))
      return new Response('Não achei.', { status: 404 });

    if (request.headers.get('Upgrade') !== 'websocket')
      return new Response('Use WebSocket.', { status: 426 });

    const sala = env.SALAS.get(env.SALAS.idFromName(partes[1]));
    return sala.fetch(request);
  },
};

/**
 * A lógica da sala, sem nada da Cloudflare, para dar para testar no Node. `ctx` precisa de storage.sql.exec,
 * storage.setAlarm, storage.deleteAll, acceptWebSocket e getWebSockets, como o de um Durable Object.
 */
export class Logica {
  constructor(ctx) {
    this.ctx = ctx;
    this.sql = ctx.storage.sql;
    this.sql.exec(`CREATE TABLE IF NOT EXISTS ops (
      seq INTEGER PRIMARY KEY AUTOINCREMENT, canal TEXT NOT NULL, op TEXT NOT NULL,
      de TEXT NOT NULL, quem TEXT NOT NULL, nonce INTEGER NOT NULL, quando INTEGER NOT NULL)`);
  }

  /** Uma conexão nova. */
  aceitar(ws) {
    this.ctx.acceptWebSocket(ws);
    ws.serializeAttachment({ ok: false, janela: 0, contagem: 0 });
  }

  mensagem(ws, texto) {
    if (typeof texto !== 'string') return this.fechar(ws, 'Só texto.');
    if (texto === 'ping') return ws.send('pong');
    if (texto.length > MAIOR_OP + 512) return this.fechar(ws, 'Mensagem grande demais.');

    const eu = ws.deserializeAttachment() || {};
    const agora = Date.now();
    const janela = Math.floor(agora / 1000);
    if (eu.janela !== janela) { eu.janela = janela; eu.contagem = 0; }
    if (++eu.contagem > POR_SEGUNDO) return this.fechar(ws, 'Rápido demais.');

    let m;
    try { m = JSON.parse(texto); } catch { return this.fechar(ws, 'Não entendi.'); }
    if (!m || typeof m !== 'object') return this.fechar(ws, 'Não entendi.');

    if (m.t === 'oi') {
      eu.ok = true;
      eu.id = String(m.id || '').slice(0, 40);
      eu.nome = String(m.nome || '?').slice(0, MAIOR_NOME);
      eu.ed = m.ed === 'Full' ? 'Full' : 'Light';
      eu.v = String(m.v || '').slice(0, 16);
      eu.time = Number.isInteger(m.time) ? m.time : 0;
      eu.fx = aparencia(m.fx);
      ws.serializeAttachment(eu);

      const ops = this.sql.exec('SELECT seq, canal, op, de, quem, nonce FROM ops ORDER BY seq').toArray()
        .map(r => [r.seq, r.canal, r.op, r.de, r.quem, r.nonce]);
      ws.send(JSON.stringify({ t: 'bem', ops, membros: this.membros() }));
      this.avisarMembros();
      return;
    }

    ws.serializeAttachment(eu);
    if (!eu.ok) return this.fechar(ws, 'Diga oi primeiro.');

    if (m.t === 'eu') {
      eu.time = Number.isInteger(m.time) ? m.time : 0;
      eu.fx = aparencia(m.fx);
      ws.serializeAttachment(eu);
      this.avisarMembros();
      return;
    }

    // Onde está o cursor de quem carrega luz nele: só repassado, nunca guardado.
    if (m.t === 'mira') {
      if (!Number.isFinite(m.x) || !Number.isFinite(m.y)) return;
      const saida = JSON.stringify({ t: 'mira', id: eu.id, x: Math.round(m.x), y: Math.round(m.y) });
      for (const outro of this.ctx.getWebSockets()) {
        if (outro === ws) continue;
        try { outro.send(saida); } catch { /* já fechou */ }
      }
      return;
    }

    if (m.t === 'op') {
      const nonce = Number.isInteger(m.n) ? m.n : 0;
      const recusar = () => ws.send(JSON.stringify({ t: 'nao', n: nonce }));

      if (!CANAIS.has(m.c) || typeof m.o !== 'string' || m.o.length === 0 || m.o.length > MAIOR_OP) return recusar();

      const total = this.sql.exec('SELECT COUNT(*) AS n FROM ops').one().n;
      const retrato = m.o[0] === '=';
      if (total >= MAIS_OPS && !retrato) return recusar();

      // Um retrato só vale se foi tirado do estado mais novo do canal.
      if (retrato) {
        const ultima = this.sql.exec('SELECT MAX(seq) AS s FROM ops WHERE canal = ?', m.c).one().s || 0;
        if ((Number.isInteger(m.base) ? m.base : -1) !== ultima) return recusar();
      }

      const seq = this.sql.exec('INSERT INTO ops (canal, op, de, quem, nonce, quando) VALUES (?, ?, ?, ?, ?, ?) RETURNING seq',
        m.c, m.o, eu.nome, eu.id, nonce, agora).one().seq;
      if (retrato) this.sql.exec('DELETE FROM ops WHERE canal = ? AND seq < ?', m.c, seq);

      const saida = JSON.stringify({ t: 'op', s: seq, c: m.c, o: m.o, de: eu.nome, id: eu.id, n: nonce });
      for (const outro of this.ctx.getWebSockets()) {
        try { outro.send(saida); } catch { /* já fechou */ }
      }

      this.ctx.storage.setAlarm(agora + ESQUECER_EM);
      return;
    }

    this.fechar(ws, 'Não entendi.');
  }

  fechou(ws) {
    try { ws.close(1000, 'tchau'); } catch { /* já fechou */ }
    this.avisarMembros(ws);
  }

  fechar(ws, motivo) {
    try { ws.send(JSON.stringify({ t: 'erro', msg: motivo })); } catch { /* já fechou */ }
    try { ws.close(1008, motivo); } catch { /* já fechou */ }
    this.avisarMembros(ws);
  }

  membros(menos) {
    const lista = [];
    for (const ws of this.ctx.getWebSockets()) {
      if (ws === menos) continue;
      const eu = ws.deserializeAttachment();
      if (eu && eu.ok) lista.push({ id: eu.id, nome: eu.nome, ed: eu.ed, v: eu.v, time: eu.time, fx: eu.fx || {} });
    }
    return lista;
  }

  avisarMembros(menos) {
    const saida = JSON.stringify({ t: 'membros', lista: this.membros(menos) });
    for (const ws of this.ctx.getWebSockets()) {
      if (ws === menos) continue;
      try { ws.send(saida); } catch { /* já fechou */ }
    }
  }

  /** Sala esquecida: some, se ninguém estiver nela. */
  async alarme() {
    if (this.ctx.getWebSockets().length > 0) {
      this.ctx.storage.setAlarm(Date.now() + ESQUECER_EM);
      return;
    }
    await this.ctx.storage.deleteAll();
  }
}

/** A sala de um mundo, como Durable Object da Cloudflare, que dorme entre as mensagens. */
export class Sala {
  constructor(ctx, env) {
    this.logica = new Logica(ctx);
    // O "ping" de cada 30 s é respondido sem acordar a sala.
    ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair('ping', 'pong'));
  }

  async fetch(request) {
    const par = new WebSocketPair();
    this.logica.aceitar(par[1]);
    return new Response(null, { status: 101, webSocket: par[0] });
  }

  async webSocketMessage(ws, texto) {
    this.logica.mensagem(ws, texto);
  }

  async webSocketClose(ws) {
    this.logica.fechou(ws);
  }

  async webSocketError(ws) {
    this.logica.fechou(ws);
  }

  async alarm() {
    await this.logica.alarme();
  }
}
