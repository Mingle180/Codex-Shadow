using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Codex Shadow Setup")]
[assembly: AssemblyDescription("Apply or restore a Windows pointer scheme for the current user")]
[assembly: AssemblyProduct("Codex Shadow")]
[assembly: AssemblyVersion("1.3.0.0")]

namespace CodexTilt {
    internal sealed class Setup : Form {
        readonly Scheme scheme;
        readonly Label status;
        readonly Button apply, restore;
        readonly RadioButton large, small;
        readonly Bitmap strip, stripSmall;
        static string L(string en, string zh) { return Language.Pick(en, zh); }
        static Bitmap Illustration(string file) {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            using (var img = Image.FromStream(stream)) return new Bitmap(img);
        }

        public Setup() {
            scheme = Scheme.ForUser();
            Text = L("Codex Shadow   /   Cursors", "Codex Shadow   /   光标");
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(494, 427);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(250,249,246);
            ForeColor = Color.FromArgb(24,24,24);
            Font = new Font("Segoe UI", 10);
            strip = Illustration("strip.png");
            stripSmall = Illustration("strip-small.png");
            var preview = new PictureBox { Image=strip, SizeMode=PictureBoxSizeMode.StretchImage,
                Bounds=new Rectangle(0,0,494,108), TabStop=false };
            Controls.Add(preview);
            Controls.Add(new Label { Text="Codex Shadow", Font=new Font(Font.FontFamily, 21, FontStyle.Bold),
                Bounds=new Rectangle(23,122,452,48) });
            Controls.Add(new Label { Bounds=new Rectangle(26,174,451,62),
                Text=L("Apply 17 cursors for this Windows account. Your previous pointers are saved on this PC for restoration.",
                    "为当前 Windows 账户应用全套 17 种光标。旧方案将备份在这台电脑上，随时可以恢复。") });
            Controls.Add(new Label { Bounds=new Rectangle(26,237,180,36),
                Text=L("Arrow size (6 cursors)", "箭头大小（6 种）"), Font=new Font(Font,FontStyle.Bold) });
            large = new RadioButton { Bounds=new Rectangle(211,231,146,36), Text=L("Large (default)", "大号（默认）"),
                AccessibleName=L("Large arrow", "大号箭头") };
            small = new RadioButton { Bounds=new Rectangle(359,231,111,36), Text=L("Small", "小号"),
                AccessibleName=L("Small arrow", "小号箭头") };
            Controls.Add(large);
            Controls.Add(small);
            small.CheckedChanged += delegate { preview.Image=small.Checked ? stripSmall : strip; };
            if (scheme.InitialSize == ArrowSize.Small) small.Checked=true; else large.Checked=true;
            status = new Label { Bounds=new Rectangle(26,287,447,64), ForeColor=Color.FromArgb(74,73,69),
                Text=L("All six arrow cursors use this size. Open CodexTilt.exe to add motion to the normal arrow.",
                    "正常、帮助、后台运行、候选、位置和人员选择的箭头同步缩放。打开 CodexTilt.exe 可启用正常箭头的倾斜效果。") };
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
            var b = new Button { Text=text, Bounds=new Rectangle(x,359,213,42),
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
                if (install) scheme.Apply(small.Checked ? ArrowSize.Small : ArrowSize.Large); else scheme.Restore();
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
            if (disposing && stripSmall != null) stripSmall.Dispose();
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
