import { DurableObject } from "cloudflare:workers";

const capacity = 20;
export default {
  fetch(req, env) {
    const url = new URL(req.url);
    const origin = req.headers.get("Origin");
    if (origin !== "https://thuonglv024.github.io" &&
        !(url.hostname === "127.0.0.1" && origin === "http://127.0.0.1:8096"))
      return new Response(null, {status:403});
    if (url.pathname !== "/room" || req.headers.get("Upgrade") !== "websocket")
      return new Response(null, {status:404});
    return env.ROOM.getByName("main").fetch(req);
  }
};

export class Room extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.sql = ctx.storage.sql;
    this.sql.exec("CREATE TABLE IF NOT EXISTS best (player TEXT PRIMARY KEY, name TEXT, score INTEGER, reached INTEGER)");
    this.sql.exec("CREATE TABLE IF NOT EXISTS latest (id INTEGER PRIMARY KEY, name TEXT, score INTEGER, stamp INTEGER)");
    this.clients = new Map(ctx.getWebSockets().map(ws => [ws,ws.deserializeAttachment()]));
    this.seq = Math.max(0,...Array.from(this.clients.values(),p=>p.order));
  }
  fetch() {
    if (this.clients.size >= 500) return new Response(null,{status:503});
    const [client,ws] = Object.values(new WebSocketPair());
    this.ctx.acceptWebSocket(ws);
    this.save(ws,{phase:"idle",order:0,until:Date.now()+60000});
    this.send(ws);
    this.schedule();
    return new Response(null,{status:101,webSocket:client});
  }
  schedule() {
    if (this.clients.size && !this.scheduled) {
      this.scheduled = true;
      this.ctx.storage.setAlarm(Date.now()+10000);
    }
  }
  save(ws,p) {
    this.clients.set(ws,p);
    ws.serializeAttachment(p);
  }
  send(target) {
    const list = [...this.clients].filter(([,p])=>p.order).sort((a,b)=>a[1].order-b[1].order);
    const ranks = [...this.sql.exec("SELECT name,score FROM best ORDER BY score DESC,reached,rowid LIMIT 5")];
    const latest = [...this.sql.exec("SELECT name,score,stamp FROM latest WHERE id=1")][0];
    const position = new Map(list.map(([ws],i)=>[ws,Math.max(0,i+1-capacity)]));
    for (const [ws,p] of this.clients) {
      if (target && target !== ws) continue;
      ws.send(JSON.stringify({phase:p.phase,position:position.get(ws)||0,
        count:Math.min(capacity,list.length),waiting:Math.max(0,list.length-capacity),latest,ranks}));
    }
  }
  advance() {
    const queue = [...this.clients].filter(([,p])=>p.order).sort((a,b)=>a[1].order-b[1].order);
    for (const [ws,p] of queue.slice(0,capacity)) {
      if (p.phase === "wait") this.save(ws,{...p,phase:"ready",until:Date.now()+45000});
    }
    this.send();
  }
  webSocketMessage(ws,raw) {
    const p=this.clients.get(ws), now=Date.now();
    if (!p) return;
    if (p.until<=now || typeof raw!=="string" || raw.length>300) return this.drop(ws);
    let m;
    try { m=JSON.parse(raw); } catch { return this.drop(ws); }
    if (m?.type==="ping") {
      if (p.phase!=="ready") this.save(ws,{...p,until:now+60000});
      ws.send('{"pong":true}');
      return;
    }
    if (m?.type==="join" && p.phase==="idle") {
      if (typeof m.id!=="string" || !/^[a-f0-9-]{36}$/.test(m.id) ||
          typeof m.name!=="string" || !/^[\p{L}\p{N} _.-]{1,16}$/u.test(m.name.trim())) return this.drop(ws);
      if ([...this.clients.values()].some(q=>q.order && q.id===m.id)) {
        ws.send('{"duplicate":true}');
        return;
      }
      this.save(ws,{phase:"wait",name:m.name.trim(),id:m.id,order:++this.seq,until:now+60000});
    } else if (m?.type==="start" && p.phase==="ready") {
      this.save(ws,{...p,phase:"run",start:now,until:now+60000});
      return this.send(ws);
    } else if (m?.type==="finish" && p.phase==="run") {
      if (Number.isSafeInteger(m.score) && m.score>=0 && m.score<=100+Math.ceil((now-p.start)*0.15)) {
        this.sql.exec("INSERT OR REPLACE INTO latest VALUES(1,?,?,?)",p.name,m.score,now);
        this.sql.exec("INSERT INTO best VALUES(?,?,?,?) ON CONFLICT(player) DO UPDATE SET name=excluded.name, score=excluded.score, reached=excluded.reached WHERE excluded.score>best.score",p.id,p.name,m.score,now);
      }
      this.save(ws,{phase:"idle",order:0,until:now+60000});
    } else if (m?.type==="leave" && p.order) {
      this.save(ws,{phase:"idle",order:0,until:now+60000});
    } else return;
    this.advance();
  }
  drop(ws) {
    if (!this.clients.delete(ws)) return;
    try { ws.close(4001,"Session ended"); } catch {}
    this.advance();
  }
  webSocketClose(ws) { this.drop(ws); }
  webSocketError(ws) { this.drop(ws); }
  alarm() {
    this.scheduled=false;
    for (const [ws,p] of this.clients) if(p.until<=Date.now()) this.drop(ws);
    this.schedule();
  }
}
