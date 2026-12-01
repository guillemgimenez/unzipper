using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Unzipper
{
    /// <summary>Registro en Windows (HKCU, sin administrador): menú contextual y asociación de archivos.</summary>
    static class Registrar
    {
        public const string ProgId = "Unzipper.Archive";
        const string Classes = @"Software\Classes\";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppKey = @"Software\Classes\Applications\Unzipper.exe";

        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        static void Notify() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }

        public static void Apply(string exe, Cfg cfg)
        {
            RemoveAll();
            string cmd = "\"" + exe + "\"";

            // ProgID: lo que se ejecuta con el doble clic
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Classes + ProgId))
            {
                k.SetValue("", L.T("progid.desc"));
                using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", exe + ",0");
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd + " /extract \"%1\"");
            }

            // "Abrir con..."
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppKey))
            {
                k.SetValue("FriendlyAppName", App.Name);
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd + " /extract \"%1\"");
                using (RegistryKey t = k.CreateSubKey("SupportedTypes"))
                    foreach (string e in App.AllExtensions) t.SetValue(e, "");
            }

            // Aparecer en Configuración > Aplicaciones predeterminadas
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(App.RegKey + @"\Capabilities"))
            {
                k.SetValue("ApplicationName", App.Name);
                k.SetValue("ApplicationDescription", L.T("app.desc"));
                using (RegistryKey f = k.CreateSubKey("FileAssociations"))
                    foreach (string e in cfg.Extensions) f.SetValue(e, ProgId);
            }
            using (RegistryKey r = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                r.SetValue(App.Name, App.RegKey + @"\Capabilities");

            foreach (string ext in cfg.Extensions)
            {
                if (cfg.ContextMenu)
                {
                    AddVerb(ext, "Unzipper.Here", L.T("ctx.here"), cmd + " /here \"%1\"", exe);
                    AddVerb(ext, "Unzipper.Folder", L.T("ctx.folder"), cmd + " /folder \"%1\"", exe);
                }
                if (cfg.Associate)
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Classes + ext))
                    {
                        using (RegistryKey o = k.CreateSubKey("OpenWithProgids")) o.SetValue(ProgId, "");
                        string prev = k.GetValue("") as string;
                        if (!string.IsNullOrEmpty(prev) && prev != ProgId)
                            using (RegistryKey p = Registry.CurrentUser.CreateSubKey(App.RegKey + @"\Prev")) p.SetValue(ext, prev);
                        k.SetValue("", ProgId);
                    }
                }
            }
            if (cfg.CompressMenu)
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Classes + @"AllFilesystemObjects\shell\Unzipper.Compress"))
                {
                    k.SetValue("MUIVerb", L.T("ctx.compress"));
                    k.SetValue("Icon", exe + ",0");
                    using (RegistryKey c = k.CreateSubKey("command")) c.SetValue("", cmd + " /compress \"%1\"");
                }
            }
            using (RegistryKey r = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (cfg.Hotkey) r.SetValue(App.Name, cmd + " /tray");
                else r.DeleteValue(App.Name, false);
            }
            Notify();
        }

        static void AddVerb(string ext, string verb, string label, string command, string exe)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Classes + @"SystemFileAssociations\" + ext + @"\shell\" + verb))
            {
                k.SetValue("MUIVerb", label);
                k.SetValue("Icon", exe + ",0");
                using (RegistryKey c = k.CreateSubKey("command")) c.SetValue("", command);
            }
        }

        /// <summary>Elimina todo lo que Unzipper registró (no borra la configuración).</summary>
        public static void RemoveAll()
        {
            RegistryKey cur = Registry.CurrentUser;
            foreach (string ext in App.AllExtensions)
            {
                cur.DeleteSubKeyTree(Classes + @"SystemFileAssociations\" + ext + @"\shell\Unzipper.Here", false);
                cur.DeleteSubKeyTree(Classes + @"SystemFileAssociations\" + ext + @"\shell\Unzipper.Folder", false);

                using (RegistryKey k = cur.OpenSubKey(Classes + ext, true))
                {
                    if (k == null) continue;
                    using (RegistryKey o = k.OpenSubKey("OpenWithProgids", true))
                        if (o != null) o.DeleteValue(ProgId, false);
                    if ((k.GetValue("") as string) == ProgId)
                    {
                        string prev = null;
                        using (RegistryKey p = cur.OpenSubKey(App.RegKey + @"\Prev"))
                            if (p != null) prev = p.GetValue(ext) as string;
                        if (!string.IsNullOrEmpty(prev)) k.SetValue("", prev);
                        else k.DeleteValue("", false);
                    }
                }
                // Limpia claves vacías para no tapar la asociación del sistema
                using (RegistryKey k = cur.OpenSubKey(Classes + ext, true))
                {
                    if (k != null)
                    {
                        using (RegistryKey o = k.OpenSubKey("OpenWithProgids", true))
                            if (o != null && o.ValueCount == 0 && o.SubKeyCount == 0) { o.Close(); k.DeleteSubKey("OpenWithProgids", false); }
                    }
                }
                using (RegistryKey k = cur.OpenSubKey(Classes + ext))
                {
                    bool empty = k != null && k.ValueCount == 0 && k.SubKeyCount == 0;
                    if (empty) { k.Close(); cur.DeleteSubKey(Classes + ext, false); }
                }
            }
            cur.DeleteSubKeyTree(Classes + @"AllFilesystemObjects\shell\Unzipper.Compress", false);
            using (RegistryKey r = cur.OpenSubKey(RunKey, true))
                if (r != null) r.DeleteValue(App.Name, false);
            cur.DeleteSubKeyTree(Classes + ProgId, false);
            cur.DeleteSubKeyTree(AppKey, false);
            cur.DeleteSubKeyTree(App.RegKey + @"\Capabilities", false);
            cur.DeleteSubKeyTree(App.RegKey + @"\Prev", false);
            using (RegistryKey r = cur.OpenSubKey(@"Software\RegisteredApplications", true))
                if (r != null) r.DeleteValue(App.Name, false);
            Notify();
        }

        /// <summary>ProgID que Windows usa realmente para la extensión (elección del usuario), o null.</summary>
        public static string UserChoiceProgId(string ext)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + ext + @"\UserChoice"))
                    return k == null ? null : k.GetValue("ProgId") as string;
            }
            catch { return null; }
        }

        public static bool DefaultAppsPending(Cfg cfg)
        {
            if (!cfg.Associate) return false;
            foreach (string ext in cfg.Extensions)
            {
                string c = UserChoiceProgId(ext);
                if (c != null && c != ProgId) return true;
            }
            return false;
        }
    }

    /// <summary>Entrada en "Aplicaciones instaladas", acceso directo y desinstalación.</summary>
    static class Installer
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Unzipper";

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Unzipper"); }
        }

        static string ShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Unzipper.lnk"); }
        }

        public static void WriteUninstallEntry(string exe)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", App.Name);
                k.SetValue("DisplayVersion", App.Version);
                k.SetValue("Publisher", "Unzipper");
                k.SetValue("URLInfoAbout", App.RepoUrl);
                k.SetValue("InstallLocation", Path.GetDirectoryName(exe));
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("UninstallString", "\"" + exe + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static bool IsInstalledCopy(string exe)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey))
            {
                if (k == null) return false;
                string loc = k.GetValue("InstallLocation") as string;
                return loc != null && string.Equals(loc.TrimEnd('\\'), Path.GetDirectoryName(exe).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void SetShortcut(string exe, bool create)
        {
            string lnk = ShortcutPath;
            if (!create) { try { File.Delete(lnk); } catch { } return; }
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
            Type st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { exe });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { App.Name });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        public const string TrayMutex = @"Local\Unzipper.Tray";
        public const string TrayExit = @"Local\Unzipper.Tray.Exit";

        public static void StartTray(string exe)
        {
            Mutex m;
            if (Mutex.TryOpenExisting(TrayMutex, out m)) { m.Dispose(); return; }
            try { Process.Start(new ProcessStartInfo(exe, "/tray") { UseShellExecute = false }); } catch { }
        }

        public static void StopTray()
        {
            EventWaitHandle e;
            if (!EventWaitHandle.TryOpenExisting(TrayExit, out e)) return;
            e.Set();
            e.Dispose();
            for (int i = 0; i < 30; i++)
            {
                Mutex m;
                if (!Mutex.TryOpenExisting(TrayMutex, out m)) return;
                m.Dispose();
                Thread.Sleep(100);
            }
        }

        public static void Uninstall(string exe)
        {
            StopTray();
            bool installed = IsInstalledCopy(exe);
            Registrar.RemoveAll();
            Registry.CurrentUser.DeleteSubKeyTree(App.RegKey, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            SetShortcut(exe, false);
            if (installed)
            {
                // El exe en ejecución no se puede borrar: lo hace un cmd tras salir.
                string dir = Path.GetDirectoryName(exe);
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + dir + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
        }
    }
}
