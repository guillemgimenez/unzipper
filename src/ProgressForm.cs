using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Unzipper
{
    /// <summary>Ventana de progreso; ejecuta la descompresión en un hilo y se cierra al terminar.</summary>
    class ProgressForm : Form
    {
        readonly Extractor ex;
        readonly string archive, mode, overwrite;
        readonly ProgressBar bar = new ProgressBar();
        readonly Label lblTitle = new Label();
        readonly Label lblFile = new Label();
        volatile bool running = true;

        public bool Success;

        public ProgressForm(Extractor extractor, string archivePath, string extractMode, string overwriteMode)
        {
            ex = extractor;
            archive = archivePath;
            mode = extractMode;
            overwrite = overwriteMode;

            Text = App.Name;
            Font = SystemFonts.MessageBoxFont;
            Icon = Dlg.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ClientSize = new Size(Dlg.S(460), Dlg.S(130));

            lblTitle.Text = L.T("extracting", System.IO.Path.GetFileName(archive));
            lblTitle.SetBounds(Dlg.S(14), Dlg.S(14), Dlg.S(432), Dlg.S(20));
            lblTitle.AutoEllipsis = true;
            lblTitle.Font = new Font(Font, FontStyle.Bold);

            lblFile.SetBounds(Dlg.S(14), Dlg.S(38), Dlg.S(432), Dlg.S(20));
            lblFile.AutoEllipsis = true;
            lblFile.ForeColor = SystemColors.GrayText;

            bar.SetBounds(Dlg.S(14), Dlg.S(62), Dlg.S(432), Dlg.S(20));
            bar.Style = ProgressBarStyle.Marquee;

            Button cancel = new Button();
            cancel.Text = L.T("cancel");
            cancel.SetBounds(Dlg.S(446) - Dlg.S(96), Dlg.S(92), Dlg.S(96), Dlg.S(28));
            cancel.Click += delegate { ex.Cancel(); };
            CancelButton = cancel;

            Controls.AddRange(new Control[] { lblTitle, lblFile, bar, cancel });

            ex.OnProgress = delegate(int p) { Ui(delegate { SetProgress(p); }); };
            ex.OnStatus = delegate(string s) { Ui(delegate { lblFile.Text = s; }); };
            ex.OnFile = delegate(string s) { Ui(delegate { lblFile.Text = s; }); };
            ex.AskPassword = delegate(bool wrong)
            {
                string result = null;
                Invoke(new Action(delegate { result = Dlg.Password(this, System.IO.Path.GetFileName(archive), wrong); }));
                return result;
            };

            Shown += delegate { new Thread(Work) { IsBackground = true }.Start(); };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (running) { ex.Cancel(); e.Cancel = true; }
            };
        }

        void Work()
        {
            bool ok = false;
            try { ok = ex.Run(archive, mode, overwrite); }
            catch (Exception e) { ex.Error = e.Message; }
            Success = ok;
            running = false;
            Ui(Close);
        }

        void SetProgress(int p)
        {
            if (p < 0) { bar.Style = ProgressBarStyle.Marquee; return; }
            bar.Style = ProgressBarStyle.Continuous;
            bar.Value = Math.Max(0, Math.Min(100, p));
        }

        void Ui(Action a)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); }
            catch (InvalidOperationException) { }
        }
    }
}
