using System.Runtime.InteropServices;
namespace CerroPhone;
static unsafe class Native {
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr CreateFile(string n, uint a, uint s, IntPtr p, uint c, uint f, IntPtr t);
  [DllImport("kernel32.dll")] public static extern bool DeviceIoControl(IntPtr h, uint c, byte[] i, int il, byte[] o, int ol, out int r, IntPtr v);
  [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
  [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
  [DllImport("winmm.dll", CharSet = CharSet.Unicode)] public static extern bool PlaySound(string n, IntPtr m, uint f);
  [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint k);
  [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern int ShowCursor(bool on);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
  [StructLayout(LayoutKind.Sequential)] struct CopyData { public IntPtr dwData; public int cbData; public IntPtr lpData; }
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, ref CopyData l, uint fl, uint ms, out IntPtr r);
  public static bool BarReady() {
    if (FindWindow("CerroBarOverlay", null) == 0) return false;
    return Core.Demo || FindWindow("CerroHubLauncher", null) != 0 || FindWindow("Shell_TrayWnd", null) == 0;
  }
  public static bool SendBar(int code, string text) {
    IntPtr dst = FindWindow("CerroBarOverlay", null); if (dst == 0) return false;
    byte[] b = System.Text.Encoding.UTF8.GetBytes(text);
    fixed (byte* p = b) {
      var cd = new CopyData { dwData = (IntPtr)code, cbData = b.Length, lpData = (IntPtr)p };
      return SendMessageTimeout(dst, 0x004A, Core.Hwnd, ref cd, 2, 400, out _) != 0;
    }
  }
  [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid g, uint f);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr h, string n, uint t, int x, int y, uint f);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
  [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu(); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr m, uint f, IntPtr id, string s); [DllImport("user32.dll")] static extern int TrackPopupMenu(IntPtr m, uint f, int x, int y, int r, IntPtr h, IntPtr rc); [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr m); [DllImport("user32.dll")] static extern bool GetCursorPos(out long p);
  delegate IntPtr Sub(IntPtr h, uint m, IntPtr w, IntPtr l, IntPtr id, IntPtr d);
  [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(IntPtr h, Sub p, IntPtr id, IntPtr d); [DllImport("comctl32.dll")] static extern IntPtr DefSubclassProc(IntPtr h, uint m, IntPtr w, IntPtr l);
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Nid { public int cb; public IntPtr h; public uint id, fl, msg; public IntPtr ico; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip; public uint st, stm; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info; public uint ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string title; public uint ifl; public Guid g; public IntPtr bi; }
  [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint m, ref Nid d);
  static Sub sub; static Nid nid; static uint tbc; static Action open, exit; static Action<int> hot; static Action<string> barCmd;
  /* Скрытая часть окна: значок в трее, клавиши громкости во время разговора, состояние экрана, команды от CerroBar */
  public static void Hook(IntPtr h, Action op, Action ex, Action<int> hk, Action<string> bc) {
    open = op; exit = ex; hot = hk; barCmd = bc; sub = Proc; SetWindowSubclass(h, sub, 1, 0); tbc = RegisterWindowMessage("TaskbarCreated");
    var g = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47"); RegisterPowerSettingNotification(h, ref g, 0);
    nid = new Nid { cb = Marshal.SizeOf<Nid>(), h = h, id = 1, fl = 7, msg = 0x8001, tip = L.T("app"), ico = LoadImage(0, Path.Combine(AppContext.BaseDirectory, "phone.ico"), 1, 32, 32, 0x10) }; Shell_NotifyIcon(0, ref nid); }
  public static void Unhook() { Shell_NotifyIcon(2, ref nid); }
  public static void Balloon(string t, string s) { var n = nid; n.fl = 0x10; n.title = t.Length > 60 ? t[..60] : t; n.info = s.Length > 250 ? s[..250] : s; Shell_NotifyIcon(1, ref n); }
  static IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l, IntPtr id, IntPtr d) {
    if (m == tbc) Shell_NotifyIcon(0, ref nid);
    else if (m == 0x004A && l != 0) {
      var cd = Marshal.PtrToStructure<CopyData>(l);
      if (cd.dwData == (IntPtr)0xCE12 && cd.cbData > 0 && cd.lpData != 0) {
        var bytes = new byte[cd.cbData]; Marshal.Copy(cd.lpData, bytes, 0, cd.cbData);
        var txt = System.Text.Encoding.UTF8.GetString(bytes);
        barCmd?.Invoke(txt); return 1;
      }
    }
    else if (m == 0x312) { hot((int)w); return 0; }
    else if (m == 0x218 && w == 0x8013 && l != 0) Core.ScreenOn = *(int*)(l + 20) != 0;
    else if (m == 0x8001) { int e = (int)l & 0xFFFF; if (e == 0x202 || e == 0x405) open(); else if (e == 0x205) { var p = CreatePopupMenu(); AppendMenu(p, 0, 1, L.T("open")); AppendMenu(p, 0, 2, L.T("exit")); GetCursorPos(out long c); SetForegroundWindow(h); int r = TrackPopupMenu(p, 0x100, (int)c, (int)(c >> 32), 0, h, 0); DestroyMenu(p); if (r == 1) open(); if (r == 2) exit(); } return 0; }
    return DefSubclassProc(h, m, w, l); }
}
