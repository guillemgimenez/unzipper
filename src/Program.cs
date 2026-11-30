using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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
                if (l == "/here") forceMode = "here";
                else if (l == "/folder") forceMode = "folder";
                else if (l == "/extract") { }
                else files.Add(a);
            }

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

        /// <summary>Descomprime un archivo y, si procede, pregunta si se borra. Devuelve false si falla o se cancela.</summary>
        static bool ExtractOne(string archive, Cfg cfg, string mode)
        {
            string name = Path.GetFileName(archive);
            if (!File.Exists(archive)) { Dlg.Error(null, L.T("err.nofile", archive)); return false; }

            string sevenZip = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "7z.exe");
            if (!File.Exists(sevenZip)) { Dlg.Error(null, L.T("err.no7z", sevenZip)); return false; }

            archive = Path.GetFullPath(archive);
            Extractor ex = new Extractor(sevenZip);
            ProgressForm pf = new ProgressForm(ex, archive, mode, cfg.Overwrite);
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
                try { Process.Start("explorer.exe", "\"" + ex.OpenTarget + "\""); } catch { }
            }
            return true;
        }
    }
}
