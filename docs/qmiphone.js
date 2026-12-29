/* A small copy of QmiPhone. Nobody is called: the people are invented and the numbers do not exist. */
(() => {
  const box = document.querySelector("#demo"); if (!box) return;
  const P = {
    dial: "M5 4h2v2H5zM11 4h2v2h-2zM17 4h2v2h-2zM5 10h2v2H5zM11 10h2v2h-2zM17 10h2v2h-2zM5 16h2v2H5zM11 16h2v2h-2zM17 16h2v2h-2z", clock: "M12 7v5l3 2M4 12a8 8 0 1 0 2.500-5.800M4 4v4h4", chat: "M4 5h16v11H11l-5 4v-4H4zM8 9h8M8 12h5", who: "M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM5 20c0-4 3-6 7-6s7 2 7 6",
    call: "M6 3l3 5-2 2c1 3 4 6 7 7l2-2 5 3c0 2-2 3-4 3C10 20 4 14 3 7c0-2 1-4 3-4z", end: "M3 14c5-5 13-5 18 0l-2 3-4-1v-3a12 12 0 0 0-6 0v3l-4 1z", back: "M9 5h11v14H9l-6-7zM12 9l5 6M17 9l-5 6", mic: "M12 14a3 3 0 0 0 3-3V6a3 3 0 0 0-6 0v5a3 3 0 0 0 3 3zM6 11a6 6 0 0 0 12 0M12 17v4", spk: "M4 9h4l5-4v14l-5-4H4zM16 9q2 3 0 6M19 7q3 5 0 10", send: "M4 4l17 8-17 8 3-8zM7 12h8", left: "M15 5l-7 7 7 7"
  };
  const PEOPLE = [{ r: "Анна Смирнова", e: "Emma Thompson", n: "+10000000001" }, { r: "Дом", e: "Home", n: "+10000000002" }, { r: "Михаил Орлов", e: "James Miller", n: "+10000000003" }, { r: "Мастерская", e: "Bike workshop", n: "+10000000004" }];
  const name = p => T(p.r, p.e), ini = s => s.split(" ").slice(0, 2).map(w => w[0]).join("").toUpperCase(), by = n => PEOPLE.find(p => p.n === n);
  const KEYS = [["1", ""], ["2", "ABC"], ["3", "DEF"], ["4", "GHI"], ["5", "JKL"], ["6", "MNO"], ["7", "PQRS"], ["8", "TUV"], ["9", "WXYZ"], ["*", ""], ["0", "+"], ["#", ""]];
  let tab = "dial", num = "", call = null, unread = { clock: 1, chat: 1 }, open = null, timer = 0, ac = null;
  const log = [{ n: PEOPLE[1].n, k: "miss", t: "9:12" }, { n: PEOPLE[0].n, k: "in", t: "" }, { n: PEOPLE[2].n, k: "out", t: "" }];
  const chats = { [PEOPLE[0].n]: [["", "Привет! Во сколько встречаемся?", "Hey! What time are we meeting?"], ["me", "В семь, у входа", "At seven, by the door"], ["", "До вечера :)", "See you tonight :)"]], [PEOPLE[3].n]: [["", "Велосипед готов, можно забирать.", "Your bike is ready to be picked up."]] };
  function tone(k) {   // the real pair of frequencies of the key
    try { ac = ac || new (window.AudioContext || window.webkitAudioContext)(); const i = "123456789*0#".indexOf(k), f = [[697, 770, 852, 941][Math.floor(i / 3)], [1209, 1336, 1477][i % 3]], g = ac.createGain(); g.gain.setValueAtTime(.05, ac.currentTime); g.gain.linearRampToValueAtTime(0, ac.currentTime + .16); g.connect(ac.destination); for (const x of f) { const o = ac.createOscillator(); o.frequency.value = x; o.connect(g); o.start(); o.stop(ac.currentTime + .17); } } catch { }
  }
  const pad = cls => `<div class="keys3 ${cls || ""}">${KEYS.map(([a, b]) => `<button type="button" data-k="${a}" aria-label="${a}">${a}<small>${b}</small></button>`).join("")}</div>`;
  function type(k) { tone(k); if (call) { call.keys = (call.keys + k).slice(-16); const t = box.querySelector(".typed"); if (t) t.textContent = call.keys; } else if (num.length < 18) { num += k; number(); } const b = box.querySelector(`[data-k="${k}"]`); if (b) { b.classList.add("on"); setTimeout(() => b.classList.remove("on"), 130); } }
  function number() { const d = box.querySelector(".num"); if (d) { d.textContent = num || T("Номер", "Number"); d.classList.toggle("none", !num); } }
  function dial(n) { if (!n) return; clearInterval(timer); call = { n, t: 0, on: false, keys: "", pad: false, mute: false, spk: false }; log.unshift({ n, k: "out", t: new Date().toLocaleTimeString(ru() ? "ru" : "en", { hour: "numeric", minute: "2-digit" }) }); draw(); setTimeout(() => { if (call && call.n === n) { call.on = true; timer = setInterval(() => { call.t++; clock(); }, 1000); clock(); } }, 1500); }
  function clock() { const t = box.querySelector(".talk time"); if (t && call) t.textContent = call.on ? `${Math.floor(call.t / 60)}:${String(call.t % 60).padStart(2, "0")}` : T("Вызов…", "Calling…"); }
  function hang() { clearInterval(timer); call = null; num = ""; draw(); }
  function draw() {
    const rail = [["dial", T("Набор", "Keypad")], ["clock", T("Недавние", "Recents")], ["chat", T("Сообщения", "Messages")], ["who", T("Контакты", "Contacts")]];
    box.innerHTML = `<div class="rail">${rail.map(([k, t]) => `<button type="button" data-t="${k}" aria-label="${t}" title="${t}" aria-pressed="${tab === k && !call}">${I(P[k])}${unread[k] ? `<em>${unread[k]}</em>` : ""}</button>`).join("")}</div><main></main>`;
    const m = box.querySelector("main"); [...box.querySelectorAll(".rail button")].forEach(b => { b.onclick = () => { tab = b.dataset.t; open = null; if (tab === "clock") unread.clock = 0; draw(); }; });
    if (call) {
      const p = by(call.n); m.innerHTML = `<div class="talk">${call.pad ? `<div class="num typed" style="height:48px;font-size:24px">${esc(call.keys)}</div>${pad()}` : `<div class="av">${p ? ini(name(p)) : I(P.who)}</div><h3>${p ? esc(name(p)) : esc(call.n)}</h3><time></time>`}<div class="acts3" style="margin-top:26px">${[["mute", P.mic, T("Микрофон", "Mute mic")], ["pad", P.dial, T("Набор", "Keypad")], ["spk", P.spk, T("Динамик", "Speaker")]].map(([k, i, t]) => `<div><button type="button" class="rnd ${call[k] ? "lit" : ""}" data-c="${k}" aria-label="${t}" aria-pressed="${call[k]}">${I(i)}</button><span>${t}</span></div>`).join("")}</div><button type="button" class="rnd end" style="margin-top:22px" aria-label="${T("Завершить", "End")}">${I(P.end)}</button></div>`;
      clock(); m.querySelector(".end").onclick = hang; [...m.querySelectorAll("[data-c]")].forEach(b => { b.onclick = () => { call[b.dataset.c] = !call[b.dataset.c]; draw(); }; });
    } else if (tab === "dial") {
      m.innerHTML = `<div class="num"></div>${pad()}<div class="acts3"><span style="width:50px"></span><button type="button" class="rnd go" aria-label="${T("Позвонить", "Call")}">${I(P.call)}</button><button type="button" class="rnd del" aria-label="${T("Стереть", "Erase")}">${I(P.back)}</button></div>`; number();
      m.querySelector(".go").onclick = () => num ? dial(num) : (num = PEOPLE[0].n, number()); m.querySelector(".del").onclick = () => { num = num.slice(0, -1); number(); };
    } else if (tab === "clock") {
      const w = { miss: T("Пропущенный", "Missed"), in: T("Входящий", "Incoming"), out: T("Исходящий", "Outgoing") };
      m.innerHTML = `<h4>${T("Недавние", "Recents")}</h4><div class="list">${log.map((x, i) => { const p = by(x.n), s = p ? name(p) : x.n; return `<button type="button" class="${x.k}" data-i="${i}"><span class="av">${p ? ini(s) : "?"}</span><div><b>${esc(s)}</b><span>${w[x.k]}${x.t ? " · " + x.t : " · " + T("вчера", "yesterday")}</span></div></button>`; }).join("")}</div>`; [...m.querySelectorAll("[data-i]")].forEach(b => { b.onclick = () => dial(log[b.dataset.i].n); });
    } else if (tab === "who") {
      m.innerHTML = `<h4>${T("Контакты", "Contacts")}</h4><div class="list">${PEOPLE.map((p, i) => `<button type="button" data-i="${i}"><span class="av">${ini(name(p))}</span><div><b>${esc(name(p))}</b><span>${p.n}</span></div></button>`).join("")}</div>`; [...m.querySelectorAll("[data-i]")].forEach(b => { b.onclick = () => dial(PEOPLE[b.dataset.i].n); });
    } else if (!open) {
      m.innerHTML = `<h4>${T("Сообщения", "Messages")}</h4><div class="list">${Object.keys(chats).map(n => { const l = chats[n].at(-1); return `<button type="button" data-n="${n}"><span class="av">${ini(name(by(n)))}</span><div><b>${esc(name(by(n)))}</b><span>${esc(l.length > 2 ? T(l[1], l[2]) : l[1])}</span></div></button>`; }).join("")}</div>`; [...m.querySelectorAll("[data-n]")].forEach(b => { b.onclick = () => { open = b.dataset.n; unread.chat = 0; draw(); }; });
    } else {
      const p = by(open); m.innerHTML = `<div style="display:flex;align-items:center;gap:12px"><button type="button" class="rnd" style="width:42px;height:42px" aria-label="${T("Назад", "Back")}">${I(P.left)}</button><div style="flex:1"><b>${esc(name(p))}</b><div style="color:#b8b8b8;font-size:14px">${p.n}</div></div><button type="button" class="rnd ring" style="width:42px;height:42px" aria-label="${T("Позвонить", "Call")}">${I(P.call)}</button></div><div class="chat">${chats[open].map(l => `<p class="${l[0]}">${esc(l.length > 2 ? T(l[1], l[2]) : l[1])}</p>`).join("")}</div><form><input maxlength="200" placeholder="${T("Сообщение", "Message")}" aria-label="${T("Сообщение", "Message")}"><button class="rnd" aria-label="${T("Отправить", "Send")}">${I(P.send)}</button></form>`;
      const c = m.querySelector(".chat"); c.scrollTop = 1e6; m.querySelector(".rnd").onclick = () => { open = null; draw(); }; m.querySelector(".ring").onclick = () => dial(open);
      m.querySelector("form").onsubmit = e => { e.preventDefault(); const v = m.querySelector("input").value.trim(), to = open; if (!v) return; chats[to].push(["me", v]); draw(); box.querySelector("input")?.focus({ preventScroll: true }); setTimeout(() => { chats[to].push(["", "Это проба, поэтому отвечает страница. В настоящей программе сообщение ушло бы через модем.", "This is a try-out, so the page is answering. In the real program the message would go out through the modem."]); if (open === to && !call && tab === "chat") { const typed = box.querySelector("input")?.value || ""; draw(); const i = box.querySelector("input"); if (i) i.value = typed; } else { unread.chat++; if (!call) draw(); } }, 1400); };
    }
    [...box.querySelectorAll("[data-k]")].forEach(b => { b.onclick = () => type(b.dataset.k); });
    let hold = 0; const z = box.querySelector('[data-k="0"]'); if (z && !call) { z.onpointerdown = () => { hold = setTimeout(() => { hold = -1; num += "+"; number(); }, 550); }; z.onclick = () => { if (hold === -1) { hold = 0; return; } clearTimeout(hold); type("0"); }; }
  }
  box.addEventListener("keydown", e => { if (e.target.tagName === "INPUT") return; if (/^[0-9*#]$/.test(e.key) && (tab === "dial" || call)) { e.preventDefault(); type(e.key); } else if (e.key === "Backspace" && tab === "dial" && !call) { num = num.slice(0, -1); number(); } });
  draw(); onLanguage(draw);
})();
