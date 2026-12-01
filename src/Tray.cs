using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Unzipper
{
    /// <summary>
    /// Proceso residente (icono en la bandeja) que escucha AltGr+Z cuando el Explorador de archivos
    /// tiene el foco sobre la lista de archivos, y comprime la selección a ZIP.
    /// </summary>
    class TrayApp : ApplicationContext
    {
        delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int l, t, r, b; }

        [StructLayout(LayoutKind.Sequential)]
        struct GUITHREADINFO
        {
            public int cbSize, flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }

        readonly HookProc proc;
        readonly Control sync;
        readonly NotifyIcon icon;
        readonly EventWaitHandle exitEvent;
        readonly RegisteredWaitHandle waitHandle;
        IntPtr hook;

        public static void Run()
        {
            bool created;
            using (Mutex m = new Mutex(true, Installer.TrayMutex, out created))
            {
                if (!created) return;
                Application.Run(new TrayApp());
            }
        }

        TrayApp()
        {
            sync = new Control();
            IntPtr force = sync.Handle;

            proc = HookCallback;
            hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(L.T("tray.settings"), null, delegate { OpenSettings(); });
            menu.Items.Add(L.T("tray.exit"), null, delegate { ExitThread(); });

            icon = new NotifyIcon();
            icon.Icon = Dlg.AppIcon;
            icon.Text = L.T("tray.tip");
            icon.ContextMenuStrip = menu;
            icon.DoubleClick += delegate { OpenSettings(); };
            icon.Visible = true;

            exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, Installer.TrayExit);
            exitEvent.Reset();
            waitHandle = ThreadPool.RegisterWaitForSingleObject(exitEvent, delegate
            {
                try { sync.BeginInvoke(new Action(ExitThread)); } catch { }
            }, null, -1, true);
        }

        static void OpenSettings()
        {
            try { Process.Start(Application.ExecutablePath); } catch { }
        }

        protected override void ExitThreadCore()
        {
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            icon.Visible = false;
            icon.Dispose();
            waitHandle.Unregister(null);
            base.ExitThreadCore();
        }

        static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (code >= 0 && wParam.ToInt32() == 0x100) // WM_KEYDOWN
                {
                    int vk = Marshal.ReadInt32(lParam);
                    if (vk == 0x5A && Down(0xA5) && !Down(0xA4) && !Down(0x10) && !Down(0xA3) && !Down(0x5B) && !Down(0x5C)) // AltGr = Alt derecho (+ Ctrl izquierdo)
                    {
                        IntPtr fg;
                        if (Cfg.Load().Hotkey && ExplorerListFocused(out fg))
                        {
                            sync.BeginInvoke(new Action<IntPtr>(OnHotkey), fg);
                            return (IntPtr)1; // la tecla no llega al Explorador
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(hook, code, wParam, lParam);
        }

        static string ClassOf(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(256);
            GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        /// <summary>Explorador en primer plano y foco en la lista de archivos (no en un cuadro de texto).</summary>
        static bool ExplorerListFocused(out IntPtr fg)
        {
            fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            string c = ClassOf(fg);
            if (c != "CabinetWClass" && c != "ExploreWClass") return false;
            uint pid;
            uint tid = GetWindowThreadProcessId(fg, out pid);
            GUITHREADINFO gi = new GUITHREADINFO();
            gi.cbSize = Marshal.SizeOf(gi);
            if (!GetGUIThreadInfo(tid, ref gi) || gi.hwndFocus == IntPtr.Zero) return false;
            string f = ClassOf(gi.hwndFocus);
            return f == "DirectUIHWND" || f == "SysListView32" || f == "SHELLDLL_DefView";
        }

        void OnHotkey(IntPtr fg)
        {
            List<string> paths = SelectedPaths(fg);
            if (paths.Count == 0) return;
            StringBuilder args = new StringBuilder("/compressnow");
            foreach (string p in paths) args.Append(' ').Append(Extractor.Quote(p));
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, args.ToString()) { UseShellExecute = false }); }
            catch { }
        }

        // ---- Selección del Explorador (Shell.Application por IDispatch)
        internal static object Get(object o, string name, params object[] args)
        {
            return o.GetType().InvokeMember(name, BindingFlags.GetProperty | BindingFlags.InvokeMethod, null, o, args);
        }

        static List<string> SelectedPaths(IntPtr fg)
        {
            List<string> result = new List<string>();
            try
            {
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                object wins = Get(shell, "Windows");
                int n = Convert.ToInt32(Get(wins, "Count"));
                for (int i = 0; i < n; i++)
                {
                    object w = null;
                    try { w = Get(wins, "Item", i); } catch { }
                    if (w == null) continue;
                    long h;
                    try { h = Convert.ToInt64(Get(w, "HWND")); } catch { continue; }
                    if (h != fg.ToInt64()) continue;
                    object doc = Get(w, "Document");
                    object sel = Get(doc, "SelectedItems");
                    int cnt = Convert.ToInt32(Get(sel, "Count"));
                    if (cnt == 0) continue; // otra pestaña de la misma ventana
                    for (int j = 0; j < cnt; j++)
                    {
                        string p = Convert.ToString(Get(Get(sel, "Item", j), "Path"));
                        if (File.Exists(p) || Directory.Exists(p)) result.Add(p);
                    }
                    break;
                }
            }
            catch { }
            return result;
        }
    }
}
