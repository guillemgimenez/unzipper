using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Unzipper
{
    /// <summary>Descomprime con 7z.exe (proceso externo) informando del progreso.</summary>
    class Extractor
    {
        class ListInfo
        {
            public bool Ok, NeedsPassword, Encrypted;
            public int Roots;
            public bool SingleRootDir;
            public string Root;
            public string Output;
        }

        static readonly Regex ProgressRx = new Regex(@"^\s*(\d{1,3})%(?:\s+\d+)?(?:\s+[-+]\s+(.*))?$", RegexOptions.Compiled);

        readonly string sevenZip;
        Process proc;
        volatile bool cancelled;
        string workDir;

        public Action<int> OnProgress;        // porcentaje, -1 = indeterminado
        public Action<string> OnStatus;       // texto de estado
        public Action<string> OnFile;         // archivo en curso
        public Func<bool, string> AskPassword; // (¿era incorrecta?) -> contraseña, o null si se cancela

        public string Dest;
        public string OpenTarget;   // carpeta donde "entrar" al terminar
        public string Error;
        public bool Cancelled { get { return cancelled; } }

        public Extractor(string sevenZipPath) { sevenZip = sevenZipPath; }

        public void Cancel()
        {
            cancelled = true;
            try { Process p = proc; if (p != null && !p.HasExited) p.Kill(); } catch { }
        }

        public bool Run(string archive, string mode, string overwrite)
        {
            string dir = Path.GetDirectoryName(archive);
            string name = Path.GetFileNameWithoutExtension(archive);
            string pw = null;

            Status(L.T("listing"));
            Progress(-1);
            ListInfo info;
            while (true)
            {
                info = List(archive, pw);
                if (cancelled) return false;
                if (info.Ok) break;
                if (info.NeedsPassword)
                {
                    pw = AskPassword(pw != null);
                    if (pw == null) { cancelled = true; return false; }
                    continue;
                }
                Error = Tail(info.Output);
                return false;
            }

            if (info.Encrypted && pw == null)
            {
                pw = AskPassword(false);
                if (pw == null) { cancelled = true; return false; }
            }

            // Una contraseña errónea dejaría archivos a medio extraer: se comprueba antes.
            if (pw != null)
            {
                while (true)
                {
                    Status(L.T("verifying"));
                    Progress(0);
                    StringBuilder log = new StringBuilder();
                    int code = Exec("t -y -bsp1 -bso1 -bse1 -sccUTF-8 " + Quote("-p" + pw) + " " + Quote(archive), log);
                    if (cancelled) return false;
                    if (code == 0) break;
                    string text = log.ToString();
                    if (text.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        text.IndexOf("Data Error in encrypted", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        pw = AskPassword(true);
                        if (pw == null) { cancelled = true; return false; }
                        continue;
                    }
                    Error = Tail(text);
                    return false;
                }
            }

            bool sub = mode == "folder" || (mode == "smart" && !info.SingleRootDir);
            bool created = false;
            string rootName = null;
            if (sub)
            {
                Dest = UniquePath(dir, name);
                created = true;
            }
            else Dest = dir;
            OpenTarget = Dest;
            if (!sub && info.SingleRootDir) rootName = info.Root;

            string sw = overwrite == "overwrite" ? "-aoa" : overwrite == "skip" ? "-aos" : "-aou";
            StringBuilder xlog = new StringBuilder();
            Progress(0);
            Status("");
            string args = "x -y -bsp1 -bso1 -bse1 -sccUTF-8 " + sw + " " + Quote("-o" + Dest) + " " +
                          (pw != null ? Quote("-p" + pw) + " " : "") + Quote(archive);
            int rc = Exec(args, xlog);
            if (rc == 0)
            {
                if (rootName != null)
                {
                    string r = Path.Combine(Dest, rootName);
                    if (Directory.Exists(r)) OpenTarget = r;
                }
                return true;
            }

            if (created) try { Directory.Delete(Dest, true); } catch { }
            if (!cancelled) Error = Tail(xlog.ToString());
            return false;
        }

        /// <summary>Crea un ZIP (compresión normal, -mx=5) con los elementos indicados de la carpeta parent.</summary>
        public bool Compress(string parent, string[] names, string zipPath)
        {
            Status("");
            Progress(0);
            workDir = parent;
            StringBuilder log = new StringBuilder();
            StringBuilder a = new StringBuilder("a -tzip -mx=5 -y -bsp1 -bso1 -bse1 -sccUTF-8 " + Quote(zipPath));
            foreach (string n in names)
                a.Append(' ').Append(Quote(n.StartsWith("-") || n.StartsWith("@") ? ".\\" + n : n));
            int rc = Exec(a.ToString(), log);
            workDir = null;
            if (rc == 0) return true;
            try { File.Delete(zipPath); } catch { }
            if (!cancelled) Error = Tail(log.ToString());
            return false;
        }

        ListInfo List(string archive, string pw)
        {
            ListInfo li = new ListInfo();
            HashSet<string> roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> dirRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool inEntries = false;
            string curRoot = null;
            StringBuilder log = new StringBuilder();

            Action<string> onLine = delegate(string l)
            {
                if (l.StartsWith("----------")) { inEntries = true; return; }
                if (inEntries && l.StartsWith("Path = "))
                {
                    string p = l.Substring(7).Replace('/', '\\');
                    while (p.StartsWith(".\\")) p = p.Substring(2);
                    if (p.Length == 0 || p == ".") { curRoot = null; return; }
                    int i = p.IndexOf('\\');
                    curRoot = i < 0 ? p : p.Substring(0, i);
                    roots.Add(curRoot);
                    if (i >= 0) dirRoots.Add(curRoot);
                }
                else if (inEntries && l == "Folder = +" && curRoot != null) dirRoots.Add(curRoot);
                else if (inEntries && l == "Encrypted = +") li.Encrypted = true;
                lock (log) log.AppendLine(l);
            };

            int code = Exec("l -slt -sccUTF-8 " + (pw != null ? Quote("-p" + pw) + " " : "") + Quote(archive), log, onLine);
            li.Output = log.ToString();
            li.Roots = roots.Count;
            foreach (string r in roots) li.Root = r;
            li.SingleRootDir = roots.Count == 1 && dirRoots.Contains(li.Root);
            li.Ok = code == 0 || (code == 1 && inEntries);
            li.NeedsPassword = !li.Ok && li.Output.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0;
            return li;
        }

        int Exec(string args, StringBuilder log)
        {
            return Exec(args, log, null);
        }

        int Exec(string args, StringBuilder log, Action<string> onLine)
        {
            ProcessStartInfo psi = new ProcessStartInfo(sevenZip, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.WorkingDirectory = workDir ?? Path.GetDirectoryName(sevenZip);

            Process p = Process.Start(psi);
            proc = p;
            if (cancelled) { try { p.Kill(); } catch { } }
            p.StandardInput.Close(); // 7z nunca debe quedarse esperando una contraseña por consola
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) lock (log) log.AppendLine(e.Data);
            };
            p.BeginErrorReadLine();

            StringBuilder line = new StringBuilder();
            int lastPct = -1;
            Action<string> handle = delegate(string l)
            {
                Match m = ProgressRx.Match(l);
                if (m.Success)
                {
                    int pct = Math.Min(100, int.Parse(m.Groups[1].Value));
                    if (pct != lastPct) { lastPct = pct; Progress(pct); }
                    if (m.Groups[2].Success && OnFile != null) OnFile(m.Groups[2].Value);
                }
                else if (onLine != null) onLine(l);
                else lock (log) log.AppendLine(l);
            };

            int ch;
            while ((ch = p.StandardOutput.Read()) >= 0)
            {
                if (ch == '\r' || ch == '\n')
                {
                    if (line.Length > 0) { string l = line.ToString(); line.Length = 0; handle(l); }
                }
                else line.Append((char)ch);
            }
            if (line.Length > 0) handle(line.ToString());
            p.WaitForExit();
            int exit = p.ExitCode;
            proc = null;
            p.Dispose();
            return exit;
        }

        void Status(string s) { if (OnStatus != null) OnStatus(s); }
        void Progress(int p) { if (OnProgress != null) OnProgress(p); }

        static string Tail(string text)
        {
            List<string> lines = new List<string>();
            foreach (string l in text.Split('\n'))
            {
                string t = l.Trim();
                if (t.Length > 0 && !t.StartsWith("7-Zip") && !t.StartsWith("Scanning") && !t.StartsWith("Extracting archive")
                    && !t.StartsWith("Path =") && !t.StartsWith("Type =") && !t.StartsWith("Physical Size")) lines.Add(t);
            }
            if (lines.Count > 12) lines.RemoveRange(0, lines.Count - 12);
            return string.Join("\n", lines.ToArray());
        }

        static string UniquePath(string dir, string name)
        {
            string p = Path.Combine(dir, name);
            for (int i = 2; Directory.Exists(p) || File.Exists(p); i++)
                p = Path.Combine(dir, name + " (" + i + ")");
            return p;
        }

        /// <summary>Escapa un argumento según las reglas de la línea de comandos de Windows.</summary>
        public static string Quote(string s)
        {
            if (s.Length > 0 && s.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return s;
            StringBuilder sb = new StringBuilder("\"");
            int bs = 0;
            foreach (char c in s)
            {
                if (c == '\\') bs++;
                else if (c == '"') { sb.Append('\\', bs * 2 + 1); sb.Append('"'); bs = 0; }
                else { sb.Append('\\', bs); bs = 0; sb.Append(c); }
            }
            sb.Append('\\', bs * 2);
            sb.Append('"');
            return sb.ToString();
        }
    }
}
