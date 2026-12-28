// Состояние телефона: сообщения, вызов, звук, контакты, журнал. Набор и отправка - только по действию пользователя.
using System.IO.MemoryMappedFiles; using System.Text; using System.Text.Json; using Microsoft.UI.Dispatching;
namespace CerroPhone;
class Contact { public string Name { get; set; } = ""; public string Number { get; set; } = ""; }
class CallRec { public string Who { get; set; } = ""; public DateTime When { get; set; } public bool In { get; set; } public bool Missed { get; set; } public int Sec { get; set; } }
class Opts { public string Ring { get; set; } = "Ring01"; public bool Vib { get; set; } = true; public bool Wake { get; set; } = true; public string[] Quick { get; set; } public int SeenMissed { get; set; } }
class Call { public int Id; public int State; public string Who = ""; public bool In, Answered; public DateTime Start = DateTime.Now, Talk; public bool Ringing => In && State != 3 && !Answered; }
static class Core {
  public static DispatcherQueue Ui; public static bool ScreenOn = true, Demo, BarAnswered; public static IntPtr Hwnd;
  public static List<Sms> All = new(); public static List<Contact> Book = new(); public static List<CallRec> Log = new(); public static Opts Opt = new(); public static Call Cur; public static string Status = "";
  public static event Action SmsChanged, CallChanged, BookChanged, LogChanged, StatusChanged; public static event Action<Sms> NewSms; public static event Action<string> MissedCall;
  static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CerroPhone");
  static readonly JsonSerializerOptions J = new() { WriteIndented = true };
  static T Rd<T>(string f, T d) { try { return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Dir, f))) ?? d; } catch { return d; } }
  static void Wr<T>(string f, T v) { if (Demo) return; try { Directory.CreateDirectory(Dir); var p = Path.Combine(Dir, f); File.WriteAllText(p + ".new", JsonSerializer.Serialize(v, J)); File.Move(p + ".new", p, true); } catch { } }
  public static void SaveOpt() => Wr("settings.json", Opt); public static void SaveBook() { Book = Book.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList(); Wr("contacts.json", Book); BookChanged?.Invoke(); } public static void SaveLog() { Wr("calls.json", Log); LogChanged?.Invoke(); }
  public static string[] Quick => Opt.Quick is { Length: > 0 } ? Opt.Quick : new[] { L.T("qr1"), L.T("qr2"), L.T("qr3"), L.T("qr4") };
  static string Tail(string n) { var d = new string(n.Where(char.IsDigit).ToArray()); return d.Length > 10 ? d[^10..] : d; }
  public static bool Same(string a, string b) => a == b || (Tail(a).Length >= 7 && Tail(a) == Tail(b));
  public static Contact Find(string n) => Book.FirstOrDefault(c => Same(c.Number, n));
  public static string Name(string n) => string.IsNullOrEmpty(n) ? "—" : Find(n)?.Name ?? n;
  static void St(string s) => Ui.TryEnqueue(() => { Status = s; StatusChanged?.Invoke(); });
  public static void Bk(Action a) => Task.Run(() => { try { a(); } catch (Exception e) { St(e.Message); } });
  static void Do(int id, params byte[][] t) => Bk(() => { if (Demo) return; var r = Qmi.Req(9, id, t); St(Qmi.Ok(r) ? "" : L.T(r == null ? "nosvc" : "fail")); });
  public static void Start() {
    Opt = Rd("settings.json", new Opts()); Book = Rd("contacts.json", new List<Contact>()); Log = Rd("calls.json", new List<CallRec>());
    Qmi.Events((v, i, d) => Ui.TryEnqueue(() => Ind(v, i, d)), () => { Qmi.Req(5, 1, Qmi.T(0x10, 1)); Qmi.Req(9, 3, Qmi.T(0x13, 1)); St(""); LoadSms(); var r = Qmi.Req(9, 0x2F); Ui.TryEnqueue(() => Calls(Qmi.Tlv(r, 0x10), Qmi.Tlv(r, 0x11))); }); }
  /* ---- сообщения ---- */
  static readonly object lg = new(); static HashSet<string> known;
  static readonly Dictionary<string, (List<Sms> parts, DateTime at)> pendingParts = new();
  static string InboxF => Path.Combine(Dir, "inbox.txt");
  static List<Sms> Inbox() {
    var list = new List<Sms>(); if (!File.Exists(InboxF)) return list;
    foreach (var l in File.ReadAllLines(InboxF)) {
      var a = l.Split('\t');
      if (a.Length == 4 && long.TryParse(a[0], out var tk))
        try { list.Add(new Sms { Out = false, When = new DateTime(tk), Who = a[1], Unread = a[2] == "1", Text = Encoding.UTF8.GetString(Convert.FromBase64String(a[3])) }); } catch { }
    }
    return list;
  }
  static void SaveInbox(List<Sms> items) {
    if (Demo) return;
    try {
      Directory.CreateDirectory(Dir);
      var p = InboxF;
      File.WriteAllLines(p + ".new", items.Select(m => m.When.Ticks + "\t" + m.Who + "\t" + (m.Unread ? "1" : "0") + "\t" + Convert.ToBase64String(Encoding.UTF8.GetBytes(m.Text))));
      File.Move(p + ".new", p, true);
    } catch { }
  }
  public static void LoadSms() => Bk(() => { if (Demo) return; lock (lg) {
    var raw = new List<Sms>(); bool any = false;
    for (byte s = 0; s < 2; s++) { var l = Qmi.Tlv(Qmi.Req(5, 0x31, Qmi.T(1, s), Qmi.T(0x11, 1)), 1); if (l == null || l.Length < 4) continue; any = true; int n = BitConverter.ToInt32(l, 0);
      for (int i = 0; i < n && 4 + 5 * i + 5 <= l.Length; i++) { var id = new[] { s }.Concat(l.Skip(4 + 5 * i).Take(4)).ToArray(); var d = Qmi.Tlv(Qmi.Req(5, 0x22, Qmi.T(1, id), Qmi.T(0x10, 1)), 1); if (d == null || d.Length < 5) continue; try { var m = Pdu.Parse(d.Skip(4).ToArray()); if (m == null) continue; m.Unread = d[0] == 1; m.Ids.Add(id); raw.Add(m); } catch { } } }
    if (!any) { St(L.T("nosvc")); }
    var o = raw.Where(m => m.Ref < 0).ToList(); foreach (var g in raw.Where(m => m.Ref >= 0).GroupBy(m => m.Who + "|" + m.Ref + "|" + m.Parts)) { var p = g.OrderBy(m => m.Part).ToList(); p[0].Text = string.Concat(p.Select(m => m.Text)); p[0].Ids = p.SelectMany(m => m.Ids).ToList(); p[0].Unread = p.Any(m => m.Unread); o.Add(p[0]); }
    string K(Sms m) => m.Who + "|" + m.When.Ticks + "|" + m.Ref; var was = known; known = o.Select(K).ToHashSet(); var fresh = was == null ? new List<Sms>() : o.Where(m => !m.Out && !was.Contains(K(m))).ToList();
    o.AddRange(Inbox()); o.AddRange(Sent());
    Ui.TryEnqueue(() => { All = o.OrderBy(m => m.When).ToList(); SmsChanged?.Invoke(); foreach (var m in fresh) NewSms?.Invoke(m); }); } });
  // Приём SMS напрямую из QMI_WMS_EVENT_REPORT_IND (TLV 0x11 — transfer_route_mt_message, когда модем не кладёт SMS в SIM/NV)
  public static Sms ParseTransferTlv(byte[] tr, out bool needAck, out uint txId) {
    needAck = false; txId = 0;
    if (tr == null || tr.Length < 8) return null;
    needAck = tr[0] == 0; txId = BitConverter.ToUInt32(tr, 1);
    byte fmt = tr[5]; int len = tr[6] | (tr[7] << 8);
    if (fmt != 6 || len <= 0 || 8 + len > tr.Length) return null;
    var m = Pdu.Parse(tr.Skip(8).Take(len).ToArray());
    if (m != null) m.Unread = true;
    return m;
  }
  static void EmitIncomingSms(Sms m) {
    lock (lg) {
      var list = Inbox(); list.Add(m); SaveInbox(list);
    }
    Ui.TryEnqueue(() => {
      All.Add(m); All = All.OrderBy(x => x.When).ToList();
      SmsChanged?.Invoke();
      NewSms?.Invoke(m);
    });
  }
  static void HandleTransferSms(byte[] d) {
    var tr = Qmi.Tlv(d, 0x11);
    if (tr == null) return;
    Sms m = null;
    try { m = ParseTransferTlv(tr, out bool needAck, out uint txId);
      if (needAck) {
        var ack = new byte[6]; BitConverter.GetBytes(txId).CopyTo(ack, 0); ack[4] = 1; ack[5] = 1;
        Bk(() => Qmi.Req(5, 0x40, Qmi.T(1, ack)));
      }
    } catch { return; }
    if (m == null) return;
    if (m.Ref < 0 || m.Parts <= 1) { EmitIncomingSms(m); return; }
    string key = m.Who + "|" + m.Ref + "|" + m.Parts;
    Sms ready = null;
    lock (pendingParts) {
      if (!pendingParts.TryGetValue(key, out var slot)) { slot = (new List<Sms>(), DateTime.UtcNow); pendingParts[key] = slot; }
      if (!slot.parts.Any(x => x.Part == m.Part)) slot.parts.Add(m);
      if (slot.parts.Count >= m.Parts) {
        pendingParts.Remove(key);
        var ord = slot.parts.OrderBy(x => x.Part).ToList();
        ready = ord[0]; ready.Text = string.Concat(ord.Select(x => x.Text)); ready.Unread = true;
      }
    }
    if (ready != null) { EmitIncomingSms(ready); return; }
    // Если одна часть потерялась в сети — всё равно отдаём пришедшее через 12 с
    Bk(() => {
      Thread.Sleep(12000);
      Sms partial = null;
      lock (pendingParts) {
        if (pendingParts.TryGetValue(key, out var slot) && (DateTime.UtcNow - slot.at).TotalSeconds >= 11) {
          pendingParts.Remove(key);
          var ord = slot.parts.OrderBy(x => x.Part).ToList();
          partial = ord[0]; partial.Text = string.Concat(ord.Select(x => x.Text)); partial.Unread = true;
        }
      }
      if (partial != null) EmitIncomingSms(partial);
    });
  }
  static string SentF => Path.Combine(Dir, "sent.txt");
  static IEnumerable<Sms> Sent() { if (!File.Exists(SentF)) yield break; foreach (var l in File.ReadAllLines(SentF)) { var a = l.Split('\t'); if (a.Length == 3) yield return new Sms { Out = true, When = new DateTime(long.Parse(a[0])), Who = a[1], Text = Encoding.UTF8.GetString(Convert.FromBase64String(a[2])) }; } }
  public static void Send(string w, string t, Action<bool> done) { St(L.T("sending")); Bk(() => { bool ok = !Demo; try { if (ok) foreach (var p in Pdu.Make(w, t)) ok &= Qmi.Ok(Qmi.Req(5, 0x20, Qmi.T(1, new byte[] { 6, (byte)p.Length, (byte)(p.Length >> 8) }.Concat(p).ToArray())));
      if (ok) { Directory.CreateDirectory(Dir); File.AppendAllText(SentF, DateTime.Now.Ticks + "\t" + w + "\t" + Convert.ToBase64String(Encoding.UTF8.GetBytes(t)) + "\r\n"); } } catch { ok = false; } St(L.T(ok ? "sent" : "fail")); Ui.TryEnqueue(() => done?.Invoke(ok)); if (ok) LoadSms(); }); }
  public static void Read(string w) { var u = All.Where(m => m.Unread && Same(m.Who, w)).ToList(); if (u.Count == 0) return; var ids = u.SelectMany(m => m.Ids).ToList(); foreach (var m in u) m.Unread = false; Bk(() => { if (!Demo) { foreach (var i in ids) Qmi.Req(5, 0x23, Qmi.T(1, i.Concat(new byte[] { 0 }).ToArray()), Qmi.T(0x10, 1)); lock (lg) { var ib = Inbox(); bool ch = false; foreach (var x in ib) if (x.Unread && Same(x.Who, w)) { x.Unread = false; ch = true; } if (ch) SaveInbox(ib); } } }); SmsChanged?.Invoke(); }
  public static void Delete(string w) { var ids = All.Where(m => Same(m.Who, w)).SelectMany(m => m.Ids).ToList(); Bk(() => { if (Demo) return; foreach (var i in ids) Qmi.Req(5, 0x24, Qmi.T(1, i[0]), Qmi.T(0x10, i.Skip(1).ToArray()), Qmi.T(0x12, 1)); if (File.Exists(SentF)) File.WriteAllLines(SentF, File.ReadAllLines(SentF).Where(l => !Same(l.Split('\t')[1], w)).ToArray()); lock (lg) { var ib = Inbox().Where(x => !Same(x.Who, w)).ToList(); SaveInbox(ib); } LoadSms(); }); }
  /* ---- вызовы ---- */
  public static void Dial(string s) { var n = new string(s.Where(c => char.IsDigit(c) || "+*#".Contains(c)).ToArray()); if (n.Length < 2 || Cur != null) return; Do(0x20, Qmi.T(1, Encoding.ASCII.GetBytes(n))); }
  public static void Answer() { if (Cur is { Ringing: true }) { RingOn(false); Do(0x22, Qmi.T(1, (byte)Cur.Id)); } }
  public static void Hang() { if (Cur != null) { RingOn(false); Do(0x21, Qmi.T(1, (byte)Cur.Id)); } }
  public static void Dtmf(char k) { if (Cur != null) Do(0x29, Qmi.T(1, (byte)Cur.Id, (byte)k)); }
  static string Num(byte[] q, int id) { if (q == null || q.Length < 1) return ""; for (int k = 0, o = 1; k < q[0] && o + 3 <= q.Length; k++) { int n = Math.Min(q[o + 2], q.Length - o - 3); if (q[o] == id) return Encoding.ASCII.GetString(q, o + 3, n); o += 3 + n; } return ""; }
  static void Ind(int v, int id, byte[] d) { if (v == 5 && id == 1) { if (Opt.Vib) Vib(250, 70); if (Qmi.Tlv(d, 0x11) != null) HandleTransferSms(d); else { LoadSms(); Bk(() => { Thread.Sleep(1200); LoadSms(); }); } } else if (v == 9 && id == 0x2E) Calls(Qmi.Tlv(d, 1), Qmi.Tlv(d, 0x10)); }
  static readonly Dictionary<int, string> second = new();
  public static void Calls(byte[] c, byte[] q) { if (c == null || c.Length < 1) return;
    for (int k = 0; k < c[0] && 1 + 7 * k + 7 <= c.Length; k++) { int o = 1 + 7 * k, id = c[o], s = c[o + 1], dr = c[o + 3]; string n = Num(q, id); bool end = s == 9 || s == 8;
      if (Cur != null && Cur.Id != id) { if (dr == 2 && !end) second[id] = n; else if (end && second.Remove(id, out var w)) { Log.Insert(0, new CallRec { Who = w, When = DateTime.Now, In = true, Missed = true }); SaveLog(); MissedCall?.Invoke(w); } continue; }   // вторая линия: только в журнал
      if (end) { if (Cur == null) continue; var x = Cur; Cur = null; BarAnswered = false; second.Clear(); RingOn(false); Voice(false); Native.SetThreadExecutionState(0x80000000); bool missed = x.In && !x.Answered && !Declined; Log.Insert(0, new CallRec { Who = x.Who, When = x.Start, In = x.In, Missed = missed, Sec = x.Talk == default ? 0 : (int)(DateTime.Now - x.Talk).TotalSeconds }); if (Log.Count > 500) Log.RemoveRange(500, Log.Count - 500); Declined = false; SaveLog(); if (missed) MissedCall?.Invoke(x.Who); CallChanged?.Invoke(); continue; }
      bool neu = Cur == null; Cur ??= new Call { Id = id, In = dr == 2 }; Cur.State = s; if (n != "") Cur.Who = n; if (s == 3 && Cur.Talk == default) { Cur.Talk = DateTime.Now; Cur.Answered = true; }
      if (neu) { Declined = false; BarAnswered = false; Native.SetThreadExecutionState(0x80000003); }
      if (Cur.Ringing) { if (neu) { Wake(); RingOn(true); } } else { RingOn(false); if (!von) Voice(true); }
      CallChanged?.Invoke(); } }
  public static bool Declined;
  /* Экран: драйвер кнопок nxkeys видит Wake и делает то же, что короткое нажатие питания, поэтому только когда экран погашен */
  public static void Wake() { if (ScreenOn || !Opt.Wake || Demo) return; try { Microsoft.Win32.Registry.SetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\nxkeys\Parameters\User", "Wake", 1); } catch (Exception e) { St(e.Message); } }
  static DispatcherQueueTimer vt; public static bool Ringing;
  public static void RingOn(bool on) { if (on == Ringing) return; Ringing = on; if (vt == null) { vt = Ui.CreateTimer(); vt.Interval = TimeSpan.FromSeconds(2); vt.Tick += (a, b) => Vib(1000, 80); }
    if (!on) { vt.Stop(); Native.PlaySound(null, 0, 0); Bk(() => VibRaw(0, 0)); return; } if (Demo) return; if (Opt.Vib) { vt.Start(); Vib(1000, 80); } Native.PlaySound(RingFile(Opt.Ring), 0, 0x20009 | 2); }
  public static string RingFile(string r) => @"C:\Windows\Media\" + r + ".wav";
  public static void Vib(int ms, byte lvl) => Bk(() => VibRaw(ms, lvl));
  static void VibRaw(int ms, byte lvl) { if (Demo) return; IntPtr h = Native.CreateFile(@"\\.\NxHaptic", 0xC0000000, 3, 0, 3, 0, 0); if (h == -1) return; Native.DeviceIoControl(h, 0x86502440, new byte[] { (byte)ms, (byte)(ms >> 8), lvl, 0 }, 4, null, 0, out _, 0); Native.CloseHandle(h); }
  static MemoryMappedViewAccessor sn; public static bool Near() { try { sn ??= MemoryMappedFile.OpenExisting(@"Global\NxSensor", MemoryMappedFileRights.Read).CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read); return sn.ReadInt32(48) == 1; } catch { return false; } }
  /* Звук разговора: драйвер nxaud, \\.\NxVoice. Описатель открыт весь вызов: закроется программа - драйвер сам вернёт звук Windows */
  static IntPtr vh = -1; static readonly object vl = new(); static bool von; static int vq; public static bool Spk, Mut, NoAudio; public static int Vol = 9;
  static bool VoiceIo(bool on, bool sp, int v, bool mt) { if (vh == -1) { if (!on) return true; vh = Native.CreateFile(@"\\.\NxVoice", 0xC0000000, 3, 0, 3, 0, 0); if (vh == -1) return false; } var i = new byte[16]; i[0] = (byte)(on ? 1 : 0); i[4] = (byte)(sp ? 1 : 0); i[8] = (byte)v; i[12] = (byte)(mt ? 1 : 0); var o = new byte[8]; bool k = Native.DeviceIoControl(vh, 0x86502480, i, 16, o, 8, out _, 0) && BitConverter.ToInt32(o, 4) == 0; if (!on || !k) { Native.CloseHandle(vh); vh = -1; } return k; }
  public static void Voice(bool on) { if ((!on && !von) || Demo) return; if (on && !von) { if (!BarAnswered) Spk = false; Mut = NoAudio = false; Native.RegisterHotKey(Hwnd, 1, 0, 0xAF); Native.RegisterHotKey(Hwnd, 2, 0, 0xAE); } if (!on) { Native.UnregisterHotKey(Hwnd, 1); Native.UnregisterHotKey(Hwnd, 2); } von = on;
    bool sp = Spk, mt = Mut; int v = Vol, q = ++vq; Bk(() => { lock (vl) { if (q != vq) return; bool k = VoiceIo(on, sp, v, mt); if (on) Ui.TryEnqueue(() => { NoAudio = !k; CallChanged?.Invoke(); }); } }); }
  public static void HotKey(int id) { if (Cur == null || !von) return; Vol = Math.Clamp(Vol + (id == 1 ? 1 : -1), 1, 10); Voice(true); CallChanged?.Invoke(); }
  public static void NotifyCall() => CallChanged?.Invoke();
  public static void Fake(string what) { Demo = true; Book = new() { new() { Name = "Анна Смирнова", Number = "+10000000001" }, new() { Name = "Max Weber", Number = "+10000000002" }, new() { Name = "Олег", Number = "+10000000003" } }; var n = DateTime.Now;
    All = new() { new() { Who = "+10000000001", Text = "Привет! Во сколько встречаемся?", When = n.AddMinutes(-50) }, new() { Who = "+10000000001", Out = true, Text = "Давай в семь, у входа", When = n.AddMinutes(-44) }, new() { Who = "+10000000001", Text = "Отлично, до вечера", When = n.AddMinutes(-40), Unread = true }, new() { Who = "+10000000002", Text = "Danke!", When = n.AddDays(-1) }, new() { Who = "INFO", Text = "Баланс пополнен", When = n.AddDays(-3) } };
    Log = new() { new() { Who = "+10000000003", When = n.AddMinutes(-12), In = true, Missed = true }, new() { Who = "+10000000001", When = n.AddHours(-2), Sec = 184 }, new() { Who = "+10000000002", When = n.AddDays(-1), In = true, Sec = 61 } };
    if (what is "incoming" or "talk") { Cur = new Call { Id = 1, In = true, State = what == "talk" ? 3 : 2, Answered = what == "talk", Talk = what == "talk" ? n.AddSeconds(-75) : default, Who = "+10000000001" }; if (what == "talk") { BarAnswered = true; Spk = true; } } CallChanged?.Invoke(); }
}
