using Microsoft.UI.Dispatching; using Microsoft.UI.Xaml; using Microsoft.Windows.AppNotifications; using Microsoft.Windows.AppNotifications.Builder;
namespace CerroPhone;
public partial class App : Application {
  internal static string[] Args; internal static MainWindow Win; static IncomingWindow inc; static BlackWindow blk; static DispatcherQueueTimer ear; static bool toast;
  public App() { InitializeComponent(); DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown; UnhandledException += (s, e) => { try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "cerrophone.log"), DateTime.Now + " " + e.Exception + "\r\n"); } catch { } e.Handled = true; }; }
  protected override void OnLaunched(LaunchActivatedEventArgs _) {
    var a = Args.Length > 0 ? Args[0] : ""; Core.Ui = DispatcherQueue.GetForCurrentThread(); bool demo = a == "demo";
    if (demo) Core.Fake(Args.Length > 1 ? Args[1] : "");
    Win = new MainWindow(); Core.Hwnd = WinRT.Interop.WindowNative.GetWindowHandle(Win); Core.CallChanged += OnCall; Core.MissedCall += OnMissed;
    Native.Hook(Core.Hwnd, () => Win.Up(), Quit, Core.HotKey, OnBarCmd);
    if (!demo) { try { var m = AppNotificationManager.Default; m.NotificationInvoked += Invoked; m.Register(L.T("app"), new Uri(Path.Combine(AppContext.BaseDirectory, "phone.ico"))); toast = true; } catch { } Core.NewSms += Note; Core.Start(); }
    ear = Core.Ui.CreateTimer(); ear.Interval = TimeSpan.FromMilliseconds(150); ear.Tick += (s, e) => Blank(Core.Cur is { State: 3 } && !Core.Spk && !Core.BarAnswered && Core.Near());
    bool hideDemo = demo && Args.Length > 1 && (Args[1] is "incoming" or "talk" or "sms") && Native.BarReady();
    if (a != "tray" && !hideDemo && !(demo && Args.Length > 1 && Args[1] == "incoming")) Win.Up();
    if (a == "calls") Win.Go("keypad"); if (demo && Args.Length > 1 && !hideDemo) Win.Go(Args[1]);
    OnCall();
    if (demo && Args.Length > 1 && Args[1] == "sms") Note(new Sms { Who = "+10000000001", Text = "Привет! Встречаемся сегодня в семь?", When = DateTime.Now, Unread = true }); }
  internal static void Quit() { Native.SendBar(0xCE11, "state=none"); Core.RingOn(false); Core.Voice(false); Native.Unhook(); try { if (toast) AppNotificationManager.Default.Unregister(); } catch { } Environment.Exit(0); }
  static string SafeVal(string s) => (s ?? "").Replace('\r', ' ').Replace('\n', '\x1F');
  static void PushCallBar() {
    var c = Core.Cur;
    if (c == null) { Native.SendBar(0xCE11, "state=none"); return; }
    string st = c.Ringing ? "ringing" : c.State == 3 ? "talk" : "dialing";
    int sec = c.State == 3 ? Math.Max(0, (int)(DateTime.Now - c.Talk).TotalSeconds) : 0;
    var sb = new System.Text.StringBuilder();
    sb.Append("state=").Append(st).Append("\nname=").Append(SafeVal(Core.Name(c.Who))).Append("\nwho=").Append(SafeVal(c.Who))
      .Append("\nsec=").Append(sec).Append("\nspk=").Append(Core.Spk ? "1" : "0").Append("\nmut=").Append(Core.Mut ? "1" : "0")
      .Append("\nvol=").Append(Core.Vol).Append("\nnoaudio=").Append(Core.NoAudio ? "1" : "0").Append("\ndemo=").Append(Core.Demo ? "1" : "0");
    var q = Core.Quick; for (int i = 0; i < Math.Min(4, q.Length); i++) sb.Append("\nq").Append(i).Append('=').Append(SafeVal(q[i]));
    Native.SendBar(0xCE11, sb.ToString());
  }
  static void OnMissed(string who) {
    Native.SendBar(0xCE14, "kind=missed\napp=" + SafeVal(L.T("app")) + "\ntitle=" + SafeVal(Core.Name(who)) + "\nbody=" + SafeVal(L.T("missedcall")) + "\nwho=" + SafeVal(who) + "\ndemo=" + (Core.Demo ? "1" : "0"));
  }
  static void OnBarCmd(string raw) {
    var kv = new Dictionary<string, string>();
    foreach (var l in raw.Split('\n')) { int q = l.IndexOf('='); if (q > 0) kv[l[..q]] = l[(q + 1)..]; }
    if (!kv.TryGetValue("cmd", out var cmd)) return;
    Core.Ui.TryEnqueue(() => {
      switch (cmd) {
        case "answer":
          Core.BarAnswered = true; Core.Spk = true;
          if (Core.Demo && Core.Cur != null) { Core.Cur.State = 3; Core.Cur.Answered = true; Core.Cur.Talk = DateTime.Now; Core.NotifyCall(); }
          else Core.Answer();
          break;
        case "decline":
          Core.Declined = true; Core.Hang();
          if (Core.Demo) { Core.Cur = null; PushCallBar(); Quit(); }
          break;
        case "end":
          Core.Hang();
          if (Core.Demo) { Core.Cur = null; PushCallBar(); Quit(); }
          break;
        case "mute": Core.Mut = !Core.Mut; Core.Voice(true); Core.NotifyCall(); break;
        case "spk": Core.Spk = !Core.Spk; Core.Voice(true); Core.NotifyCall(); break;
        case "vol": if (kv.TryGetValue("v", out var vs) && int.TryParse(vs, out var v)) { Core.Vol = Math.Clamp(v, 1, 10); Core.Voice(true); Core.NotifyCall(); } break;
        case "dtmf": if (kv.TryGetValue("k", out var ks) && ks.Length > 0) Core.Dtmf(ks[0]); break;
        case "reply":
          kv.TryGetValue("who", out var w); kv.TryGetValue("text", out var t);
          if (kv.TryGetValue("decline", out var d) && d == "1") { Core.Declined = true; Core.Hang(); if (Core.Demo) { Core.Cur = null; PushCallBar(); } }
          if (!string.IsNullOrWhiteSpace(w) && !string.IsNullOrWhiteSpace(t)) { Core.Read(w); if (!Core.Demo) Core.Send(w, t, ok => { if (!ok) Win.OpenChat(w, t); }); }
          if (Core.Demo && kv.TryGetValue("decline", out var d2) && d2 == "1") Quit();
          break;
        case "open":
          Core.BarAnswered = false;
          if (kv.TryGetValue("who", out var ow) && !string.IsNullOrEmpty(ow)) Win.OpenChat(ow); else Win.Up();
          break;
        case "read": if (kv.TryGetValue("who", out var rw) && !string.IsNullOrEmpty(rw)) Core.Read(rw); break;
      }
    });
  }
  static void OnCall() { var c = Core.Cur; bool bar = Native.BarReady(); PushCallBar();
    if (c is { Ringing: true } && !bar) { if (inc == null) { inc = new IncomingWindow(); inc.Up(); } inc.Fill(); } else { inc?.Close(); inc = null; }
    if (c != null && !c.Ringing) { if (!Win.InCall && !(bar && Core.BarAnswered)) Win.Up(); } Win.CallUi();
    if (c is { State: 3 }) ear.Start(); else { ear.Stop(); Blank(false); } }
  static void Blank(bool on) { if (on == (blk != null)) return; if (on) { blk = new BlackWindow(); blk.Up(); } else { blk.Close(); blk = null; } }   // AMOLED: чёрный экран у уха не светит и не ловит щёку
  static void Note(Sms m) { Core.Wake(); if (Win.Showing(m.Who) && !Core.Demo) return;
    bool canReply = m.Who.Any(char.IsDigit) && !m.Who.Any(char.IsLetter);
    var sb = new System.Text.StringBuilder();
    sb.Append("name=").Append(SafeVal(Core.Name(m.Who))).Append("\nwho=").Append(SafeVal(m.Who)).Append("\ntext=").Append(SafeVal(m.Text))
      .Append("\ncanreply=").Append(canReply ? "1" : "0").Append("\ndemo=").Append(Core.Demo ? "1" : "0");
    var q = Core.Quick; for (int i = 0; i < Math.Min(4, q.Length); i++) sb.Append("\nq").Append(i).Append('=').Append(SafeVal(q[i]));
    bool sentBar = Native.SendBar(0xCE13, sb.ToString());
    if (Core.Demo) return;
    if (Native.FindWindow("Shell_TrayWnd", null) == 0 && sentBar) return;
    if (!toast) { Native.Balloon(Core.Name(m.Who), m.Text); return; }
    var b = new AppNotificationBuilder().AddArgument("who", m.Who).AddText(Core.Name(m.Who)).AddText(m.Text); if (canReply) b.AddTextBox("t", L.T("text"), "").AddButton(new AppNotificationButton(L.T("send")).AddArgument("who", m.Who).AddArgument("do", "send").SetInputId("t")); try { AppNotificationManager.Default.Show(b.BuildNotification()); } catch { Native.Balloon(Core.Name(m.Who), m.Text); } }
  static void Invoked(AppNotificationManager s, AppNotificationActivatedEventArgs e) { var g = new Dictionary<string, string>(e.Arguments); e.UserInput.TryGetValue("t", out var t); Core.Ui.TryEnqueue(() => { if (!g.TryGetValue("who", out var w)) { Win.Up(); return; } if (g.ContainsKey("do")) { if (!string.IsNullOrWhiteSpace(t)) { Core.Read(w); Core.Send(w, t, ok => { if (!ok) Win.OpenChat(w, t); }); } } else Win.OpenChat(w); }); }
  [STAThread] static int Main(string[] a) {
    if (a.Length > 1 && a[0] == "test") {
      var w = new StringWriter();
      foreach (var t in new[] { "Hello {test} €", "Привет, проверка", new string('a', 200), new string('я', 100) }) {
        var p = Pdu.Make("+10000000000", t).Select(x => Pdu.Parse(x)).OrderBy(x => x.Part).ToList();
        w.WriteLine((string.Concat(p.Select(x => x.Text)) == t && p[0].Who == "+10000000000") + " " + p.Count);
      }
      // Проверка разбора TLV 0x11 (transfer-route SMS)
      var deliv = new byte[] { 0x07, 0x91, 0x97, 0x62, 0x99, 0x00, 0x00, 0xF0, 0x04, 0x0B, 0x91, 0x10, 0x00, 0x00, 0x00, 0x00, 0xF1, 0x00, 0x08, 0x62, 0x21, 0x82, 0x30, 0x54, 0x00, 0x21, 0x0C, 0x04, 0x1F, 0x04, 0x40, 0x04, 0x38, 0x04, 0x32, 0x04, 0x35, 0x04, 0x42 };
      var tr = new byte[8 + deliv.Length]; tr[0] = 0; BitConverter.GetBytes(42u).CopyTo(tr, 1); tr[5] = 6; tr[6] = (byte)deliv.Length; tr[7] = (byte)(deliv.Length >> 8); Array.Copy(deliv, 0, tr, 8, deliv.Length);
      var pm = Core.ParseTransferTlv(tr, out bool ack, out uint tx);
      w.WriteLine("TLV11=" + (pm != null && pm.Text == "Привет" && ack && tx == 42));
      File.WriteAllText(a[1], w.ToString()); return 0;
    }
    Args = a; bool demo = a.Length > 0 && a[0] == "demo"; using var m = new Mutex(true, demo ? "CerroPhoneDemo" : "CerroPhone", out bool first); using var ev = new EventWaitHandle(false, EventResetMode.AutoReset, demo ? "CerroPhoneDemoShow" : "CerroPhoneShow"); if (!first) { ev.Set(); return 0; }
    new Thread(() => { while (ev.WaitOne()) Core.Ui?.TryEnqueue(() => Win?.Up()); }) { IsBackground = true }.Start();
    WinRT.ComWrappersSupport.InitializeComWrappers(); Start(p => { SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread())); new App(); }); return 0; }
}
