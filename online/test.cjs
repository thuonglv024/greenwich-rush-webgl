const WS=require('ws'),assert=require('node:assert/strict');
const clients=[];
async function until(test) {
  for(let n=0;n<300;n++){
    if(test()) return;
    await new Promise(r=>setTimeout(r,50));
  }
  throw Error('Timed out: '+test);
}
async function test(){
  for(let i=0;i<25;i++){
    const s=new WS('ws://127.0.0.1:8796/room',{origin:'http://127.0.0.1:8096'});
    clients.push(s);
    s.on('message',msg=>{s.data=JSON.parse(msg)});
    s.post=(type,score)=>s.send(JSON.stringify({type,score,id:s.id,name:'P'+i}));
    s.id=crypto.randomUUID();
    await until(()=>s.data);
    s.post('join');
    await until(()=>s.data.phase!=='idle');
  }
  assert.equal(clients.filter(s=>s.data.phase==='ready').length,20);
  assert.deepEqual(clients.slice(20).map(s=>s.data.position),[1,2,3,4,5]);
  for(const s of clients.slice(0,20))s.post('start');
  await until(()=>clients.slice(0,20).every(s=>s.data.phase==='run'));
  clients[0].post('finish',11);
  await until(()=>clients[20].data.phase==='ready');
  assert.equal(clients[21].data.position,1);
  clients[0].post('join');
  await until(()=>clients[0].data.position===5);
  clients[1].close();
  await until(()=>clients[21].data.phase==='ready');
  for(let i=2;i<8;i++)clients[i].post('finish',i*10);
  await until(()=>clients[0].data.phase==='ready' && clients[0].data.ranks.length===5 && clients[0].data.count===18);
  assert.deepEqual(clients[0].data.ranks.map(r=>r.score),[70,60,50,40,30]);
  clients[7].post('join');
  await until(()=>clients[7].data.phase==='ready');
  clients[7].post('start');
  clients[7].post('finish',90);
  await until(()=>clients[7].data.phase==='idle');
  assert.deepEqual(clients[7].data.ranks.map(r=>r.score),[90,60,50,40,30]);
  console.log('OK 20 active, 5 FIFO, death, rejoin, disconnect, personal best and top five');
}
test().finally(()=>clients.forEach(s=>s.close()));
