using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Unzipper
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Cfg cfg = Cfg.Load();
            L.Set(cfg.Language);

            string forceMode = null;
            string action = "extract";
            List<string> files = new List<string>();
            foreach (string a in args)
            {
                string l = a.ToLowerInvariant();
                if (l == "/uninstall")
                {
                    if (Dlg.Show(null, App.Name, L.T("uninstall.q"), SystemIcons.Question, L.T("yes"), L.T("no")) == 0)
                    {
                        try { Installer.Uninstall(Application.ExecutablePath); Dlg.Info(null, L.T("uninstall.done")); }
                        catch (Exception ex) { Dlg.Error(null, L.T("error.generic", ex.Message)); return 1; }
                    }
                    return 0;
                }
                if (l == "/tray") { TrayApp.Run(); return 0; }
                if (l == "/here") forceMode = "here";
                else if (l == "/folder") forceMode = "folder";
                else if (l == "/compress") action = "compress";       // desde el menú contextual (se agrupan las selecciones)
                else if (l == "/compressnow") action = "compressnow"; // lista completa de rutas (atajo AltGr+Z)
                else if (l == "/extract") { }
                else files.Add(a);
            }

            if (action == "compress")
            {
                files = Gather(files);
                if (files == null || files.Count == 0) return 0;
                return CompressFlow(files) ? 0 : 1;
            }
            if (action == "compressnow")
                return CompressFlow(files) ? 0 : 1;

            if (files.Count == 0)
            {
                Application.Run(new SettingsForm());
                return 0;
            }

            int errors = 0;
            foreach (string f in files)
                if (!ExtractOne(f, cfg, forceMode ?? cfg.Mode)) errors++;
            return errors == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------------ Descomprimir

        /// <summary>Descomprime un archivo y, si procede, pregunta si se borra. Devuelve false si falla o se cancela.</summary>
        static bool ExtractOne(string archive, Cfg cfg, string mode)
        {
            string name = Path.GetFileName(archive);
            if (!File.Exists(archive)) { Dlg.Error(null, L.T("err.nofile", archive)); return false; }

            string sevenZip = SevenZipPath();
            if (!File.Exists(sevenZip)) { Dlg.Error(null, L.T("err.no7z", sevenZip)); return false; }

            archive = Path.GetFullPath(archive);
            Extractor ex = new Extractor(sevenZip);
            string full = archive;
            ProgressForm pf = new ProgressForm(ex, L.T("extracting", name), full,
                delegate { return ex.Run(full, mode, cfg.Overwrite); });
            Application.Run(pf);

            if (!pf.Success)
            {
                if (!ex.Cancelled) Dlg.Error(null, L.T("err.extract", name, ex.Error));
                return false;
            }

            // Solo se ofrece borrar si 7-Zip terminó sin ningún aviso (código 0).
            bool delete = false;
            if (cfg.DeleteMode == "always") delete = true;
            else if (cfg.DeleteMode == "ask")
                delete = Dlg.Show(null, App.Name, L.T("done.q", name), SystemIcons.Question, L.T("del.yes"), L.T("del.no")) == 0;

            if (delete)
            {
                try
                {
                    if (cfg.Recycle)
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(archive,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                    else File.Delete(archive);
                }
                catch (Exception e) { Dlg.Error(null, L.T("del.failed", e.Message)); }
            }

            if (cfg.OpenFolder && ex.OpenTarget != null)
            {
                OpenInExplorer(ex.OpenTarget, null);
            }
            return true;
        }

        // ------------------------------------------------------------------ Explorador en primer plano

        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        /// <summary>Abre una carpeta en el Explorador (opcionalmente seleccionando un archivo) y la trae al frente.</summary>
        static void OpenInExplorer(string folder, string select)
        {
            string args = select != null ? "/select,\"" + select + "\"" : "\"" + folder + "\"";
            try { Process.Start("explorer.exe", args); } catch { return; }
            string want = folder.TrimEnd('\\');
            for (int i = 0; i < 40; i++)   // hasta ~6 s
            {
                Thread.Sleep(150);
                IntPtr h = FindExplorerWindow(want);
                if (h != IntPtr.Zero) { BringToFront(h); return; }
            }
        }

        static IntPtr FindExplorerWindow(string folder)
        {
            try
            {
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                object wins = TrayApp.Get(shell, "Windows");
                int n = Convert.ToInt32(TrayApp.Get(wins, "Count"));
                for (int i = 0; i < n; i++)
                {
                    object w = null;
                    try { w = TrayApp.Get(wins, "Item", i); } catch { }
                    if (w == null) continue;
                    string url = null;
                    try { url = Convert.ToString(TrayApp.Get(w, "LocationURL")); } catch { }
                    if (string.IsNullOrEmpty(url) || !url.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) continue;
                    string local = new Uri(url).LocalPath.TrimEnd('\\');
                    if (string.Equals(local, folder, StringComparison.OrdinalIgnoreCase))
                        return new IntPtr(Convert.ToInt64(TrayApp.Get(w, "HWND")));
                }
            }
            catch { }
            return IntPtr.Zero;
        }

        static void BringToFront(IntPtr h)
        {
            if (IsIconic(h)) ShowWindow(h, 9); // SW_RESTORE
            // Windows solo deja pasar al frente a quien comparte la entrada con la ventana activa.
            uint pid;
            uint fgThread = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            uint me = GetCurrentThreadId();
            bool attached = fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true);
            BringWindowToTop(h);
            SetForegroundWindow(h);
            if (attached) AttachThreadInput(me, fgThread, false);
        }

        static string SevenZipPath()
        {
            return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "7z.exe");
        }

        // ------------------------------------------------------------------ Comprimir

        /// <summary>
        /// El menú contextual lanza un proceso por elemento seleccionado. Todos anotan su ruta en una cola
        /// y el primero que consigue el mutex espera a que deje de crecer y procesa el conjunto.
        /// </summary>
        static List<string> Gather(List<string> mine)
        {
            string queue = Path.Combine(Path.GetTempPath(), "Unzipper-queue.txt");
            long now = DateTime.UtcNow.Ticks;
            StringBuilder sbq = new StringBuilder();
            foreach (string item in mine) sbq.Append(now).Append('\t').Append(item).Append('\n');
            string text = sbq.ToString();
            for (int i = 0; i < 40; i++)
            {
                try { File.AppendAllText(queue, text, Encoding.UTF8); break; }
                catch (IOException) { Thread.Sleep(30); }
            }

            Mutex m = new Mutex(false, @"Local\Unzipper.Compress");
            bool owned = false;
            try
            {
                try { owned = m.WaitOne(8000); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned || !File.Exists(queue)) return null; // otro proceso ya se ha llevado mi ruta

                long last = -1;
                int stable = 0;
                while (stable < 2)
                {
                    Thread.Sleep(250);
                    long len;
                    try { len = new FileInfo(queue).Length; } catch { len = -1; }
                    if (len == last) stable++; else { stable = 0; last = len; }
                }

                string taken = queue + "." + Process.GetCurrentProcess().Id;
                try { File.Move(queue, taken); } catch { return null; }
                List<string> result = new List<string>();
                foreach (string line in File.ReadAllLines(taken, Encoding.UTF8))
                {
                    int tab = line.IndexOf('\t');
                    long ticks;
                    if (tab < 0 || !long.TryParse(line.Substring(0, tab), out ticks)) continue;
                    if (DateTime.UtcNow.Ticks - ticks > 10L * TimeSpan.TicksPerSecond) continue; // entrada vieja de una ejecución interrumpida
                    string p = line.Substring(tab + 1).Trim();
                    if (p.Length > 0 && !result.Contains(p, StringComparer.OrdinalIgnoreCase)) result.Add(p);
                }
                try { File.Delete(taken); } catch { }
                return result;
            }
            finally
            {
                if (owned) { try { m.ReleaseMutex(); } catch { } }
                m.Dispose();
            }
        }

        static bool Contains(this List<string> list, string v, StringComparer cmp)
        {
            foreach (string s in list) if (cmp.Equals(s, v)) return true;
            return false;
        }

        static string UniqueFile(string dir, string baseName, string ext)
        {
            string p = Path.Combine(dir, baseName + ext);
            for (int i = 2; File.Exists(p) || Directory.Exists(p); i++)
                p = Path.Combine(dir, baseName + " (" + i + ")" + ext);
            return p;
        }

        static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Trim().TrimEnd('.');
        }

        static bool CompressFlow(List<string> input)
        {
            List<string> items = new List<string>();
            foreach (string raw in input)
            {
                string p = raw.TrimEnd('\\', '/');
                if (File.Exists(p) || Directory.Exists(p)) items.Add(p);
            }
            if (items.Count == 0) return false;

            string parent = Path.GetDirectoryName(items[0]);
            if (string.IsNullOrEmpty(parent)) return false; // unidad raíz
            List<string> names = new List<string>();
            foreach (string p in items)
                if (string.Equals(Path.GetDirectoryName(p), parent, StringComparison.OrdinalIgnoreCase))
                    names.Add(Path.GetFileName(p));

            string baseName;
            if (names.Count == 1)
            {
                string only = Path.Combine(parent, names[0]);
                baseName = Directory.Exists(only) ? names[0] : Path.GetFileNameWithoutExtension(names[0]);
            }
            else
            {
                string def = Path.GetFileName(parent);
                if (string.IsNullOrEmpty(def)) def = "Archive";
                string typed = Dlg.Prompt(null, L.T("name.title"), L.T("name.prompt"), def);
                if (typed == null) return false;
                if (typed.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) typed = typed.Substring(0, typed.Length - 4);
                baseName = typed;
            }
            baseName = Sanitize(baseName);
            if (baseName.Length == 0) baseName = "Archive";
            string zip = UniqueFile(parent, baseName, ".zip");

            string sevenZip = SevenZipPath();
            if (!File.Exists(sevenZip)) { Dlg.Error(null, L.T("err.no7z", sevenZip)); return false; }

            Extractor ex = new Extractor(sevenZip);
            string[] arr = names.ToArray();
            ProgressForm pf = new ProgressForm(ex, L.T("compressing", Path.GetFileName(zip)), zip,
                delegate { return ex.Compress(parent, arr, zip); });
            Application.Run(pf);

            if (!pf.Success)
            {
                if (!ex.Cancelled) Dlg.Error(null, L.T("err.compress", ex.Error));
                return false;
            }
            OpenInExplorer(Path.GetDirectoryName(zip), zip);
            return true;
        }
    }
}
