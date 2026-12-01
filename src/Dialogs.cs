using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Unzipper
{
    /// <summary>Cuadros de diálogo propios, para que los botones salgan en el idioma elegido en Unzipper.</summary>
    static class Dlg
    {
        static float scale;
        static Icon appIcon;

        /// <summary>Escala un tamaño en píxeles según el DPI de pantalla.</summary>
        public static int S(int px)
        {
            if (scale == 0)
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            return (int)Math.Round(px * scale);
        }

        public static Icon AppIcon
        {
            get
            {
                if (appIcon == null)
                {
                    try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                    catch { appIcon = SystemIcons.Application; }
                }
                return appIcon;
            }
        }

        public static Form NewForm(string title)
        {
            Form f = new Form();
            f.Text = title;
            f.Font = SystemFonts.MessageBoxFont;
            f.Icon = AppIcon;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MinimizeBox = false;
            f.MaximizeBox = false;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            f.Padding = new Padding(S(14));
            return f;
        }

        static Button NewButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(S(84), S(28));
            b.Padding = new Padding(S(6), 0, S(6), 0);
            b.Margin = new Padding(S(6), S(10), 0, 0);
            return b;
        }

        /// <summary>Devuelve el índice del botón pulsado; cerrar la ventana equivale al último botón.</summary>
        public static int Show(IWin32Window owner, string title, string text, Icon icon, params string[] buttons)
        {
            Form f = NewForm(title);
            f.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            f.TopMost = owner == null;
            int result = buttons.Length - 1;

            TableLayoutPanel t = new TableLayoutPanel();
            t.AutoSize = true;
            t.ColumnCount = 2;
            t.RowCount = 2;

            PictureBox pic = new PictureBox();
            pic.Image = icon.ToBitmap();
            pic.SizeMode = PictureBoxSizeMode.AutoSize;
            pic.Margin = new Padding(0, 0, S(14), 0);
            t.Controls.Add(pic, 0, 0);

            Label lab = new Label();
            lab.Text = text;
            lab.AutoSize = true;
            lab.MaximumSize = new Size(S(420), 0);
            lab.Margin = new Padding(0, S(4), 0, 0);
            t.Controls.Add(lab, 1, 0);

            FlowLayoutPanel bp = new FlowLayoutPanel();
            bp.AutoSize = true;
            bp.FlowDirection = FlowDirection.RightToLeft;
            bp.Anchor = AnchorStyles.Right;
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                int idx = i;
                Button b = NewButton(buttons[i]);
                b.Click += delegate { result = idx; f.Close(); };
                bp.Controls.Add(b);
                if (i == 0) f.AcceptButton = b;
                if (i == buttons.Length - 1 && buttons.Length > 1) f.CancelButton = b;
            }
            t.Controls.Add(bp, 0, 1);
            t.SetColumnSpan(bp, 2);

            f.Controls.Add(t);
            f.ShowDialog(owner);
            f.Dispose();
            return result;
        }

        public static void Error(IWin32Window owner, string text)
        {
            Show(owner, L.T("error.title"), text, SystemIcons.Error, L.T("ok"));
        }

        public static void Info(IWin32Window owner, string text)
        {
            Show(owner, App.Name, text, SystemIcons.Information, L.T("ok"));
        }

        /// <summary>Pide la contraseña de un archivo. Devuelve null si se cancela.</summary>
        public static string Password(IWin32Window owner, string archiveName, bool wrong)
        {
            Form f = NewForm(L.T("pw.title"));
            f.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            f.TopMost = owner == null;
            string result = null;

            FlowLayoutPanel p = new FlowLayoutPanel();
            p.FlowDirection = FlowDirection.TopDown;
            p.WrapContents = false;
            p.AutoSize = true;

            Label lab = new Label();
            lab.Text = L.T("pw.prompt", archiveName);
            lab.AutoSize = true;
            lab.MaximumSize = new Size(S(380), 0);
            p.Controls.Add(lab);

            if (wrong)
            {
                Label w = new Label();
                w.Text = L.T("pw.wrong");
                w.ForeColor = Color.Firebrick;
                w.AutoSize = true;
                w.Margin = new Padding(3, 6, 3, 0);
                p.Controls.Add(w);
            }

            TextBox tb = new TextBox();
            tb.UseSystemPasswordChar = true;
            tb.Width = S(380);
            tb.Margin = new Padding(3, 8, 3, 0);
            p.Controls.Add(tb);

            FlowLayoutPanel bp = new FlowLayoutPanel();
            bp.AutoSize = true;
            bp.FlowDirection = FlowDirection.RightToLeft;
            bp.Width = S(380);
            Button cancel = NewButton(L.T("cancel"));
            Button ok = NewButton(L.T("ok"));
            cancel.Click += delegate { f.Close(); };
            ok.Click += delegate { result = tb.Text; f.Close(); };
            bp.Controls.Add(cancel);
            bp.Controls.Add(ok);
            p.Controls.Add(bp);
            f.AcceptButton = ok;
            f.CancelButton = cancel;

            f.Controls.Add(p);
            f.Shown += delegate { tb.Focus(); };
            f.ShowDialog(owner);
            f.Dispose();
            return result;
        }

        /// <summary>Pide un texto. Devuelve null si se cancela.</summary>
        public static string Prompt(IWin32Window owner, string title, string prompt, string initial)
        {
            Form f = NewForm(title);
            f.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            f.TopMost = owner == null;
            string result = null;

            FlowLayoutPanel p = new FlowLayoutPanel();
            p.FlowDirection = FlowDirection.TopDown;
            p.WrapContents = false;
            p.AutoSize = true;
            Label lab = new Label();
            lab.Text = prompt;
            lab.AutoSize = true;
            p.Controls.Add(lab);
            TextBox tb = new TextBox();
            tb.Text = initial;
            tb.Width = S(380);
            tb.Margin = new Padding(3, 8, 3, 0);
            p.Controls.Add(tb);

            FlowLayoutPanel bp = new FlowLayoutPanel();
            bp.AutoSize = true;
            bp.FlowDirection = FlowDirection.RightToLeft;
            bp.Width = S(380);
            Button cancel = NewButton(L.T("cancel"));
            Button ok = NewButton(L.T("ok"));
            cancel.Click += delegate { f.Close(); };
            ok.Click += delegate { result = tb.Text; f.Close(); };
            bp.Controls.Add(cancel);
            bp.Controls.Add(ok);
            p.Controls.Add(bp);
            f.AcceptButton = ok;
            f.CancelButton = cancel;
            f.Controls.Add(p);
            f.Shown += delegate { tb.Focus(); tb.SelectAll(); };
            f.ShowDialog(owner);
            f.Dispose();
            return result;
        }

        /// <summary>Si alguna extensión sigue en manos de otra aplicación, ofrece abrir Configuración de Windows.</summary>
        public static void OfferDefaultApps(IWin32Window owner, Cfg cfg)
        {
            if (!Registrar.DefaultAppsPending(cfg)) return;
            if (Show(owner, App.Name, L.T("assoc.note"), SystemIcons.Information, L.T("open.settings"), L.T("later")) == 0)
            {
                try { Process.Start("ms-settings:defaultapps"); } catch { }
            }
        }
    }
}
