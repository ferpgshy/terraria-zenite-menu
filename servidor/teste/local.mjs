// Roda a sala no próprio PC, sem a Cloudflare, para testar o mod: node teste/local.mjs [porta]
// Usa a mesma lógica (Logica) do servidor de verdade, com um WebSocket mínimo e o SQLite do Node.

import http from 'node:http';
import crypto from 'node:crypto';
import { DatabaseSync } from 'node:sqlite';
import { Logica } from '../src/index.js';

const porta = Number(process.argv[2] || 8787);
const salas = new Map();

function novaSala() {
  const db = new DatabaseSync(':memory:');
  const conexoes = new Set();
  const ctx = {
    storage: {
      sql: {
        exec(query, ...valores) {
          const q = query.trim();
          if (/^CREATE/i.test(q)) { db.exec(q); return resultado([]); }
          const comando = db.prepare(q);
          if (/^SELECT/i.test(q) || /RETURNING/i.test(q)) return resultado(comando.all(...valores));
          comando.run(...valores);
          return resultado([]);
        },
      },
      setAlarm() {},
      async deleteAll() {},
    },
    acceptWebSocket(ws) { conexoes.add(ws); },
    getWebSockets() { return [...conexoes]; },
  };
  return { logica: new Logica(ctx), conexoes };
}

function resultado(linhas) {
  return { toArray: () => linhas, one: () => linhas[0] };
}

function quadro(texto, opcode = 1) {
  const dados = Buffer.from(texto, 'utf8');
  let cabeca;
  if (dados.length < 126) cabeca = Buffer.from([0x80 | opcode, dados.length]);
  else if (dados.length < 65536) { cabeca = Buffer.alloc(4); cabeca[0] = 0x80 | opcode; cabeca[1] = 126; cabeca.writeUInt16BE(dados.length, 2); }
  else { cabeca = Buffer.alloc(10); cabeca[0] = 0x80 | opcode; cabeca[1] = 127; cabeca.writeBigUInt64BE(BigInt(dados.length), 2); }
  return Buffer.concat([cabeca, dados]);
}

const servidor = http.createServer((req, res) => {
  res.writeHead(200, { 'content-type': 'text/plain; charset=utf-8' });
  res.end('Sala local do Zênite\n');
});

servidor.on('upgrade', (req, socket) => {
  const m = /^\/sala\/([0-9a-f]{64})$/.exec(req.url);
  if (!m) { socket.destroy(); return; }

  const chave = crypto.createHash('sha1').update(req.headers['sec-websocket-key'] + '258EAFA5-E914-47DA-95CA-C5AB0DC85B11').digest('base64');
  socket.write('HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: ' + chave + '\r\n\r\n');

  if (!salas.has(m[1])) salas.set(m[1], novaSala());
  const sala = salas.get(m[1]);

  let anexo = null, aberto = true;
  const ws = {
    send(texto) { if (aberto) socket.write(quadro(texto)); },
    close() { if (aberto) { aberto = false; try { socket.end(Buffer.from([0x88, 0])); } catch {} } sala.conexoes.delete(ws); },
    serializeAttachment(a) { anexo = JSON.parse(JSON.stringify(a)); },
    deserializeAttachment() { return anexo; },
  };
  sala.logica.aceitar(ws);
  console.log('conectou', m[1].slice(0, 8));

  let buffer = Buffer.alloc(0), partes = [];
  socket.on('data', pedaco => {
    buffer = Buffer.concat([buffer, pedaco]);
    while (buffer.length >= 2) {
      const fim = (buffer[0] & 0x80) !== 0, opcode = buffer[0] & 0x0f;
      let tamanho = buffer[1] & 0x7f, pos = 2;
      if (tamanho === 126) { if (buffer.length < 4) return; tamanho = buffer.readUInt16BE(2); pos = 4; }
      else if (tamanho === 127) { if (buffer.length < 10) return; tamanho = Number(buffer.readBigUInt64BE(2)); pos = 10; }
      const mascara = (buffer[1] & 0x80) !== 0;
      if (buffer.length < pos + (mascara ? 4 : 0) + tamanho) return;
      const chaveM = mascara ? buffer.subarray(pos, pos + 4) : null;
      pos += mascara ? 4 : 0;
      const dados = Buffer.from(buffer.subarray(pos, pos + tamanho));
      if (chaveM) for (let i = 0; i < dados.length; i++) dados[i] ^= chaveM[i % 4];
      buffer = buffer.subarray(pos + tamanho);

      if (opcode === 8) { sala.conexoes.delete(ws); aberto = false; socket.end(); sala.logica.fechou(ws); return; }
      if (opcode === 9) { socket.write(quadro(dados.toString('utf8'), 10)); continue; }
      if (opcode === 10) continue;
      partes.push(dados);
      if (!fim) continue;
      const texto = Buffer.concat(partes).toString('utf8');
      partes = [];
      try { sala.logica.mensagem(ws, texto); } catch (e) { console.error(e); }
    }
  });
  socket.on('close', () => { if (sala.conexoes.has(ws)) { sala.conexoes.delete(ws); aberto = false; sala.logica.fechou(ws); } });
  socket.on('error', () => {});
});

servidor.listen(porta, () => console.log('Sala local do Zênite em ws://localhost:' + porta));
