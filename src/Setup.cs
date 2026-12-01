using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;

namespace Unzipper
{
    /// <summary>Instalador autocontenido: lleva dentro payload.zip (Unzipper.exe + 7-Zip).</summary>
    static class SetupProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Cfg cfg = Cfg.Load();
            L.Set(cfg.Language);

            foreach (string a in args)
            {
                if (a.Equals("/S", StringComparison.OrdinalIgnoreCase))
                {
                    try { Install(cfg, true); return 0; }
                    catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
                }
            }
            Application.Run(new SetupForm(cfg));
            return 0;
        }

        public static string Install(Cfg cfg, bool shortcut)
        {
            Installer.StopTray();
            string target = Installer.DefaultDir;
            Directory.CreateDirectory(target);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("payload.zip"))
            using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue;
                    string dest = Path.Combine(target, Path.GetFileName(e.Name));
                    using (Stream o = File.Create(dest))
                    using (Stream i = e.Open()) i.CopyTo(o);
                }
            }
            string exe = Path.Combine(target, "Unzipper.exe");
            cfg.Save();
            Registrar.Apply(exe, cfg);
            Installer.WriteUninstallEntry(exe);
            Installer.SetShortcut(exe, shortcut);
            if (cfg.Hotkey) Installer.StartTray(exe);
            return exe;
        }
    }

    class SetupForm : Form
    {
        Cfg cfg;
        ComboBox cbLang;
        CheckBox chkCtx, chkAssoc, chkHotkey, chkShortcut, chkOpen;

        public SetupForm(Cfg c)
        {
            cfg = c;
            Font = SystemFonts.MessageBoxFont;
            Icon = Dlg.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Dlg.S(16));
            BuildUi(true, true);
        }

        static CheckBox Check(string text, bool v)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Checked = v;
            c.AutoSize = true;
            c.MaximumSize = new Size(Dlg.S(440), 0);
            c.Margin = new Padding(Dlg.S(3), Dlg.S(4), Dlg.S(3), Dlg.S(2));
            return c;
        }

        void BuildUi(bool shortcut, bool open)
        {
            SuspendLayout();
            Controls.Clear();
            Text = L.T("setup.title");

            FlowLayoutPanel p = new FlowLayoutPanel();
            p.FlowDirection = FlowDirection.TopDown;
            p.WrapContents = false;
            p.AutoSize = true;
            p.MinimumSize = new Size(Dlg.S(460), 0);

            Label intro = new Label();
            intro.Text = L.T("setup.intro");
            intro.AutoSize = true;
            intro.MaximumSize = new Size(Dlg.S(440), 0);
            intro.Margin = new Padding(Dlg.S(3), 0, 0, Dlg.S(10));
            p.Controls.Add(intro);

            string[] keys = { "auto", "ca", "es", "en" };
            cbLang = new ComboBox();
            cbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            cbLang.Width = Dlg.S(300);
            cbLang.Items.AddRange(new[] { L.T("lang.auto"), L.Names[0], L.Names[1], L.Names[2] });
            cbLang.Tag = keys;
            cbLang.SelectedIndex = Math.Max(0, Array.IndexOf(keys, cfg.Language));
            cbLang.SelectionChangeCommitted += delegate
            {
                bool s = chkShortcut.Checked, o = chkOpen.Checked;
                Read();
                L.Set(cfg.Language);
                BuildUi(s, o);
            };
            Label ll = new Label();
            ll.Text = L.T("lang.label");
            ll.AutoSize = true;
            ll.Margin = new Padding(Dlg.S(3), 0, 0, Dlg.S(2));
            p.Controls.Add(ll);
            p.Controls.Add(cbLang);

            chkCtx = Check(L.T("ctx.menu"), cfg.ContextMenu);
            chkAssoc = Check(L.T("assoc") + " (.zip, .rar)", cfg.Associate);
            chkHotkey = Check(L.T("opt.hotkey"), cfg.Hotkey);
            chkShortcut = Check(L.T("setup.shortcut"), shortcut);
            chkOpen = Check(L.T("setup.open"), open);
            chkCtx.Margin = new Padding(Dlg.S(3), Dlg.S(12), 0, Dlg.S(2));
            p.Controls.Add(chkCtx);
            p.Controls.Add(chkAssoc);
            p.Controls.Add(chkHotkey);
            p.Controls.Add(chkShortcut);
            p.Controls.Add(chkOpen);

            FlowLayoutPanel bp = new FlowLayoutPanel();
            bp.FlowDirection = FlowDirection.RightToLeft;
            bp.AutoSize = true;
            bp.Width = Dlg.S(440);
            bp.Margin = new Padding(0, Dlg.S(14), 0, 0);
            Button cancel = new Button();
            cancel.Text = L.T("cancel");
            Button install = new Button();
            install.Text = L.T("setup.install");
            foreach (Button b in new[] { cancel, install })
            {
                b.AutoSize = true;
                b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                b.MinimumSize = new Size(Dlg.S(96), Dlg.S(30));
                b.Margin = new Padding(Dlg.S(6), 0, 0, 0);
                bp.Controls.Add(b);
            }
            cancel.Click += delegate { Close(); };
            install.Click += delegate { DoInstall(); };
            AcceptButton = install;
            CancelButton = cancel;
            p.Controls.Add(bp);

            Controls.Add(p);
            ResumeLayout(true);
        }

        void Read()
        {
            cfg.Language = ((string[])cbLang.Tag)[cbLang.SelectedIndex];
            cfg.ContextMenu = chkCtx.Checked;
            cfg.Associate = chkAssoc.Checked;
            cfg.CompressMenu = chkCtx.Checked;
            cfg.Hotkey = chkHotkey.Checked;
        }

        void DoInstall()
        {
            Read();
            L.Set(cfg.Language);
            string exe;
            try { exe = SetupProgram.Install(cfg, chkShortcut.Checked); }
            catch (IOException ex) { Dlg.Error(this, L.T("setup.running", ex.Message)); return; }
            catch (UnauthorizedAccessException ex) { Dlg.Error(this, L.T("setup.running", ex.Message)); return; }
            catch (Exception ex) { Dlg.Error(this, L.T("error.generic", ex.Message)); return; }

            Dlg.Info(this, L.T("setup.done"));
            Dlg.OfferDefaultApps(this, cfg);
            if (chkOpen.Checked)
            {
                try { Process.Start(exe); } catch { }
            }
            Close();
        }
    }
}
