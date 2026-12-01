using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Unzipper
{
    /// <summary>Ventana que se abre al ejecutar Unzipper sin argumentos.</summary>
    class SettingsForm : Form
    {
        Cfg cfg;
        ComboBox cbLang, cbMode, cbOver, cbDel;
        CheckBox chkCtx, chkAssoc, chkCompress, chkHotkey, chkRecycle, chkOpen;
        readonly List<CheckBox> extChecks = new List<CheckBox>();

        public SettingsForm()
        {
            cfg = Cfg.Load();
            Font = SystemFonts.MessageBoxFont;
            Icon = Dlg.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Dlg.S(14));
            L.Set(cfg.Language);
            BuildUi();
        }

        // ---------- helpers de construcción
        static ComboBox Combo(string[] keys, string[] labels, string current)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Width = Dlg.S(340);
            c.Items.AddRange(labels);
            c.Tag = keys;
            int i = Array.IndexOf(keys, current);
            c.SelectedIndex = i < 0 ? 0 : i;
            return c;
        }

        static string Key(ComboBox c) { return ((string[])c.Tag)[c.SelectedIndex]; }

        static CheckBox Check(string text, bool value)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Checked = value;
            c.AutoSize = true;
            c.MaximumSize = new Size(Dlg.S(500), 0);
            c.Margin = new Padding(Dlg.S(3), Dlg.S(4), Dlg.S(3), Dlg.S(2));
            return c;
        }

        static TableLayoutPanel Grid()
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.AutoSize = true;
            t.ColumnCount = 2;
            return t;
        }

        static void Row(TableLayoutPanel t, string label, Control c)
        {
            Label l = new Label();
            l.Text = label;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(0, Dlg.S(4), Dlg.S(12), Dlg.S(4));
            c.Margin = new Padding(0, Dlg.S(3), 0, Dlg.S(3));
            t.Controls.Add(l);
            t.Controls.Add(c);
        }

        static GroupBox Group(string title, Control inner)
        {
            GroupBox g = new GroupBox();
            g.Text = title;
            g.AutoSize = true;
            g.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g.Padding = new Padding(Dlg.S(10), Dlg.S(4), Dlg.S(10), Dlg.S(8));
            g.Margin = new Padding(0, Dlg.S(6), 0, Dlg.S(6));
            g.MinimumSize = new Size(Dlg.S(560), 0);
            inner.Dock = DockStyle.Fill;
            g.Controls.Add(inner);
            return g;
        }

        void BuildUi()
        {
            SuspendLayout();
            Controls.Clear();
            extChecks.Clear();
            Text = L.T("settings.title");

            FlowLayoutPanel root = new FlowLayoutPanel();
            root.FlowDirection = FlowDirection.TopDown;
            root.WrapContents = false;
            root.AutoSize = true;

            // Idioma
            string[] langKeys = { "auto", "ca", "es", "en" };
            string[] langLabels = { L.T("lang.auto"), L.Names[0], L.Names[1], L.Names[2] };
            cbLang = Combo(langKeys, langLabels, cfg.Language);
            TableLayoutPanel gl = Grid();
            Row(gl, L.T("lang.label"), cbLang);
            root.Controls.Add(gl);
            cbLang.SelectionChangeCommitted += delegate
            {
                ReadControls();
                L.Set(cfg.Language);
                BuildUi();
            };

            // Integración
            FlowLayoutPanel gi = new FlowLayoutPanel();
            gi.FlowDirection = FlowDirection.TopDown;
            gi.WrapContents = false;
            gi.AutoSize = true;
            chkCtx = Check(L.T("ctx.menu"), cfg.ContextMenu);
            chkAssoc = Check(L.T("assoc"), cfg.Associate);
            chkCompress = Check(L.T("opt.compress"), cfg.CompressMenu);
            chkHotkey = Check(L.T("opt.hotkey"), cfg.Hotkey);
            gi.Controls.Add(chkCtx);
            gi.Controls.Add(chkAssoc);
            gi.Controls.Add(chkCompress);
            gi.Controls.Add(chkHotkey);
            Label le = new Label();
            le.Text = L.T("ext.label");
            le.AutoSize = true;
            le.Margin = new Padding(Dlg.S(3), Dlg.S(8), 0, 0);
            gi.Controls.Add(le);
            FlowLayoutPanel fe = new FlowLayoutPanel();
            fe.AutoSize = true;
            fe.MaximumSize = new Size(Dlg.S(520), 0);
            foreach (string ext in App.AllExtensions)
            {
                CheckBox c = Check(ext, cfg.Extensions.Contains(ext));
                extChecks.Add(c);
                fe.Controls.Add(c);
            }
            gi.Controls.Add(fe);
            root.Controls.Add(Group(L.T("grp.integration"), gi));

            // Descompresión
            FlowLayoutPanel gx = new FlowLayoutPanel();
            gx.FlowDirection = FlowDirection.TopDown;
            gx.WrapContents = false;
            gx.AutoSize = true;
            TableLayoutPanel t = Grid();
            cbMode = Combo(new[] { "here", "folder", "smart" },
                new[] { L.T("mode.here"), L.T("mode.folder"), L.T("mode.smart") }, cfg.Mode);
            cbOver = Combo(new[] { "rename", "overwrite", "skip" },
                new[] { L.T("over.rename"), L.T("over.overwrite"), L.T("over.skip") }, cfg.Overwrite);
            cbDel = Combo(new[] { "ask", "always", "never" },
                new[] { L.T("delm.ask"), L.T("delm.always"), L.T("delm.never") }, cfg.DeleteMode);
            Row(t, L.T("mode.label"), cbMode);
            Row(t, L.T("over.label"), cbOver);
            Row(t, L.T("del.label"), cbDel);
            gx.Controls.Add(t);
            chkRecycle = Check(L.T("recycle"), cfg.Recycle);
            chkOpen = Check(L.T("openfolder"), cfg.OpenFolder);
            gx.Controls.Add(chkRecycle);
            gx.Controls.Add(chkOpen);
            root.Controls.Add(Group(L.T("grp.extract"), gx));

            // Pie: acerca de
            LinkLabel about = new LinkLabel();
            about.Text = L.T("about", App.Version);
            about.AutoSize = true;
            about.Margin = new Padding(Dlg.S(3), Dlg.S(6), 0, Dlg.S(6));
            about.LinkClicked += delegate
            {
                try { Process.Start(App.RepoUrl); } catch { }
            };
            root.Controls.Add(about);

            // Botones
            TableLayoutPanel bt = new TableLayoutPanel();
            bt.AutoSize = true;
            bt.ColumnCount = 4;
            bt.MinimumSize = new Size(Dlg.S(560), 0);
            bt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Button bu = Btn(L.T("uninstall"));
            bu.Visible = Installer.IsInstalledCopy(Application.ExecutablePath);
            bu.Click += delegate { DoUninstall(); };
            Button bs = Btn(L.T("save"));
            bs.Click += delegate { DoSave(); };
            Button bc = Btn(L.T("cancel"));
            bc.Click += delegate { Close(); };
            bt.Controls.Add(bu, 0, 0);
            bt.Controls.Add(new Label(), 1, 0);
            bt.Controls.Add(bs, 2, 0);
            bt.Controls.Add(bc, 3, 0);
            AcceptButton = bs;
            CancelButton = bc;
            root.Controls.Add(bt);

            Controls.Add(root);
            ResumeLayout(true);
        }

        static Button Btn(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(Dlg.S(90), Dlg.S(30));
            b.Margin = new Padding(Dlg.S(6), Dlg.S(6), 0, 0);
            return b;
        }

        void ReadControls()
        {
            cfg.Language = Key(cbLang);
            cfg.Mode = Key(cbMode);
            cfg.Overwrite = Key(cbOver);
            cfg.DeleteMode = Key(cbDel);
            cfg.Recycle = chkRecycle.Checked;
            cfg.OpenFolder = chkOpen.Checked;
            cfg.ContextMenu = chkCtx.Checked;
            cfg.Associate = chkAssoc.Checked;
            cfg.CompressMenu = chkCompress.Checked;
            cfg.Hotkey = chkHotkey.Checked;
            cfg.Extensions = new List<string>();
            foreach (CheckBox c in extChecks) if (c.Checked) cfg.Extensions.Add(c.Text);
        }

        void DoSave()
        {
            ReadControls();
            L.Set(cfg.Language);
            try
            {
                cfg.Save();
                Registrar.Apply(Application.ExecutablePath, cfg);
            }
            catch (Exception ex)
            {
                Dlg.Error(this, L.T("error.generic", ex.Message));
                return;
            }
            try
            {
                Installer.StopTray();   // se reinicia para aplicar idioma y opciones
                if (cfg.Hotkey) Installer.StartTray(Application.ExecutablePath);
            }
            catch { }
            Dlg.OfferDefaultApps(this, cfg);
            Close();
        }

        void DoUninstall()
        {
            if (Dlg.Show(this, App.Name, L.T("uninstall.q"), SystemIcons.Question, L.T("yes"), L.T("no")) != 0) return;
            try { Installer.Uninstall(Application.ExecutablePath); }
            catch (Exception ex) { Dlg.Error(this, L.T("error.generic", ex.Message)); return; }
            Dlg.Info(this, L.T("uninstall.done"));
            Close();
        }
    }
}
