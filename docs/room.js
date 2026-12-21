(() => {
  const byId = id => document.getElementById(id);
  const panel = byId('lobby'), nick = byId('nick'), action = byId('enter');
  const note = byId('notice'), canvas = byId('unity-canvas');
  const rotate = byId('rotate');
  const portrait = matchMedia('(orientation: portrait)');
  const mobile = navigator.userAgentData?.mobile || /iPhone|iPod|Android.*Mobile/i.test(navigator.userAgent)
    || (navigator.maxTouchPoints > 0 && Math.min(screen.width,screen.height) <= 600);
  function fitPhone() {
    const compact = Math.min(innerWidth,innerHeight) <= 540 && Math.max(innerWidth,innerHeight) <= 1024;
    document.documentElement.classList.toggle('phone', Boolean(mobile || compact));
  }
  fitPhone();
  window.addEventListener('resize', fitPhone);
  let pending = '', loading = 'Đang tải game…';
  function needsRotation() {
    // A software keyboard can make a portrait viewport wider than it is tall.
    if (mobile && screen.orientation?.type) return screen.orientation.type.startsWith('portrait') || portrait.matches;
    if (mobile && typeof window.orientation === 'number') return window.orientation % 180 === 0 || portrait.matches;
    return portrait.matches && (mobile || window.innerWidth <= 540);
  }
  function checkRotation() {
    if (pending && phase === 'idle' && !needsRotation()) {
      const name = pending;
      pending = '';
      phase = 'joining';
      send('join',{name,id:player});
    }
    rotate.hidden = !(pending || (phase === 'ready' && needsRotation()));
    panel.inert = !rotate.hidden;
    if (!rotate.hidden) byId('cancel-rotate').focus();
    else if (phase === 'ready') canvas.focus();
  }
  byId('cancel-rotate').onclick = () => {
    pending = '';
    if (phase === 'ready') send('leave');
    else { render(); action.focus(); }
  };
  const recheck = () => { if (pending || phase === 'ready') render(); };
  window.addEventListener('resize', recheck);
  screen.orientation?.addEventListener?.('change', recheck);
  let socket, ready = false, phase = 'offline', ending = false, last = 0;
  let player = crypto.randomUUID(), result = '';
  try {
    player = localStorage.rushPlayer || player;
    localStorage.rushPlayer = player;
    nick.value = localStorage.rushNick || '';
  } catch {}
  // Prevent Unity from consuming keystrokes while the form is open.
  for (const key of ['keydown','keyup','keypress']) {
    window.addEventListener(key, e => {
      if (!panel.hidden || !rotate.hidden) e.stopImmediatePropagation();
    }, true);
  }
  function send(type, fields = {}) {
    if (socket.readyState === WebSocket.OPEN) socket.send(JSON.stringify({type,...fields}));
  }
  function render() {
    checkRotation();
    const waiting = phase === 'wait';
    panel.hidden = ending || phase === 'ready' || phase === 'run';
    action.disabled = phase !== 'lost' && (!ready || phase === 'joining' || phase === 'offline');
    action.textContent = phase === 'lost' ? 'Tải lại' : waiting ? 'Rời hàng đợi' :
      !ready ? loading : phase === 'offline' ? 'Đang kết nối…' : phase === 'joining' ? 'Đang vào phòng…' : result ? 'Chơi lại' : 'Vào chơi';
    nick.disabled = waiting || phase === 'joining' || phase === 'lost';
    byId('last').textContent = result;
  }
  function lost(message) {
    if (phase === 'lost') return;
    pending = '';
    phase = 'lost';
    ending = false;
    note.textContent = typeof message === 'string' ? message : 'Mất kết nối hoặc hết thời gian chờ. Hãy tải lại để vào phòng.';
    render();
    socket.close();
  }
  window.rushRoom = {
    playing: () => rotate.hidden && (phase === 'ready' || phase === 'run') && !ending,
    progress(n) {
      loading = n >= .99 ? 'Đang khởi động…' : 'Đang tải game · ' + Math.floor(n*100) + '%';
      if (!ready && phase !== 'lost') action.textContent = loading;
    },
    failed() { lost('Chưa tải được game. Kiểm tra mạng rồi thử lại.'); },
    loaded() { ready = true; render(); },
    event(kind, score) {
      if (kind === 1) send('start');
      if (kind === 2) {
        ending = true;
        result = 'Lượt vừa rồi · ' + score + ' điểm';
        send('finish',{score});
      }
      if (kind === 3) {
        ending = false;
        render();
      }
    }
  };
  byId('entry').onsubmit = e => {
    e.preventDefault();
    if (phase === 'lost') return location.reload();
    if (phase === 'wait') return send('leave');
    if (phase !== 'idle' || !ready) return;
    const name = nick.value.trim().normalize('NFC');
    if (!/^[\p{L}\p{N} _.-]{1,16}$/u.test(name)) {
      note.textContent = 'Nhập 1–16 ký tự gồm chữ, số, dấu cách hoặc . _ -';
      return nick.focus();
    }
    try { localStorage.rushNick = name; } catch {}
    nick.blur();
    if (mobile && document.fullscreenEnabled && !document.fullscreenElement) {
      document.documentElement.requestFullscreen({navigationUI:'hide'}).catch(() => {});
    }
    pending = name;
    render();
  };
  socket = new WebSocket(location.hostname === '127.0.0.1'
    ? 'ws://127.0.0.1:8796/room'
    : 'wss://greenwich-rush-room.thuonglv-workspace.workers.dev/room');
  socket.onclose = lost;
  socket.onopen = () => { last = Date.now(); };
  socket.onmessage = e => {
    if (phase === 'lost') return;
    last = Date.now();
    const data = JSON.parse(e.data);
    if (data.pong) return;
    if (data.duplicate) {
      phase = 'idle';
      note.textContent = 'Bạn đang giữ lượt ở tab khác.';
      return render();
    }

    phase = data.phase;
    byId('count').textContent = data.count + '/20 đang chơi · ' + data.waiting + ' chờ';
    note.textContent = data.position ? 'Bạn đang chờ ở vị trí ' + data.position + '. Đến lượt sẽ tự vào.' :
      'Mỗi lượt có 45 giây để bắt đầu.';
    byId('ranks').replaceChildren(...Array.from({length:5},(_,i)=>{
      const row = document.createElement('li'), points = document.createElement('strong');
      const rank = data.ranks[i];
      points.textContent = rank ? rank.score : '—';
      row.append(points,document.createTextNode(rank ? rank.name : 'Chưa có điểm'));
      return row;
    }));
    render();
  };
  setInterval(()=>{
    if (socket.readyState !== WebSocket.OPEN) return;
    if (Date.now()-last > 50000) return lost();
    send('ping');
  },15000);
  window.addEventListener('pageshow', e => { if (e.persisted) location.reload(); });
  window.addEventListener('pagehide',()=>socket.close());
  render();
})();
