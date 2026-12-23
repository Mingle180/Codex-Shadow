using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Codex Shadow Setup")]
[assembly: AssemblyDescription("Apply or restore a Windows pointer scheme for the current user")]
[assembly: AssemblyProduct("Codex Shadow")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace CodexTilt {
    internal sealed class Setup : Form {
        readonly Scheme scheme;
        readonly Label status;
        readonly Button apply, restore;
        readonly Bitmap strip;
        static string L(string en, string zh) { return Language.Pick(en, zh); }

        public Setup() {
            scheme = Scheme.ForUser();
            Text = L("Codex Shadow   /   Cursors", "Codex Shadow   /   光标");
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(494, 374);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(250,249,246);
            ForeColor = Color.FromArgb(24,24,24);
            Font = new Font("Segoe UI", 10);
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("strip.png"))
            using (var img = Image.FromStream(stream)) strip = new Bitmap(img);
            Controls.Add(new PictureBox { Image=strip, SizeMode=PictureBoxSizeMode.StretchImage,
                Bounds=new Rectangle(0,0,494,108), TabStop=false });
            Controls.Add(new Label { Text="Codex Shadow", Font=new Font(Font.FontFamily, 21, FontStyle.Bold),
                Bounds=new Rectangle(23,122,452,48) });
            Controls.Add(new Label { Bounds=new Rectangle(26,174,451,62),
                Text=L("Apply 17 cursors for this Windows account. Your previous pointers are saved on this PC for restoration.",
                    "为当前 Windows 账户应用全套 17 种光标。旧方案将备份在这台电脑上，随时可以恢复。") });
            status = new Label { Bounds=new Rectangle(26,238,447,60), ForeColor=Color.FromArgb(74,73,69),
                Text=L("For motion, open CodexTilt.exe after applying the cursors. You can also use the set on its own.",
                    "需要倾斜效果时，应用后打开 CodexTilt.exe 即可。") };
            Controls.Add(status);
            apply = MakeButton(25, L("Apply cursors", "应用光标"), true);
            restore = MakeButton(255, L("Restore previous", "恢复原方案"), false);
            restore.Enabled = scheme.CanRestore;
            apply.Click += delegate { Change(true); };
            restore.Click += delegate { Change(false); };
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
        }

        Button MakeButton(int x, string text, bool dark) {
            var b = new Button { Text=text, Bounds=new Rectangle(x,306,213,42),
                FlatStyle=FlatStyle.Flat, ForeColor=dark ? Color.White : ForeColor,
                BackColor=dark ? ForeColor : BackColor, Cursor=Cursors.Hand };
            b.FlatAppearance.BorderSize = dark ? 0 : 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(173,170,164);
            Controls.Add(b);
            return b;
        }
        void Change(bool install) {
            if (!install && MessageBox.Show(this, L(
                "Replace your current pointers with the ones saved before the first application?",
                "将当前指针替换为首次应用前备份的指针吗？"), Text, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            apply.Enabled = restore.Enabled = false;
            UseWaitCursor = true;
            try {
                if (install) scheme.Apply(); else scheme.Restore();
                status.Text = install ? L("Applied. Open CodexTilt.exe to add motion. Run Setup.exe again to restore your previous pointers.",
                    "应用成功。打开 CodexTilt.exe 可启用倾斜。再次运行 Setup.exe 即可恢复原方案。") :
                    L("Your previous pointers have been restored.", "已恢复原来的光标方案。");
            } catch (Exception ex) {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            } finally {
                UseWaitCursor = false;
                apply.Enabled = true;
                restore.Enabled = scheme.CanRestore;
            }
        }
        protected override void Dispose(bool disposing) {
            if (disposing && strip != null) strip.Dispose();
            base.Dispose(disposing);
        }
        [STAThread] static void Main() {
            bool first;
            using (var mutex = new Mutex(false, @"Local\CodexShadow_PointerSetup", out first)) {
                if (!first) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var form = new Setup()) Application.Run(form);
            }
        }
    }
}
