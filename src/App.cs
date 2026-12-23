using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyTitle("CodexTilt")]
[assembly: AssemblyDescription("An optional spring tilt for the Codex Shadow arrow")]
[assembly: AssemblyProduct("Codex Shadow")]
[assembly: AssemblyVersion("1.3.0.0")]

namespace CodexTilt {
    internal sealed class Tray : NativeWindow, IDisposable {
        internal const string Title="Codex Shadow B2 Tilt [742D-891C-C1A4]";
        internal const int Cmd=0x8000+209, Report=Cmd+1;
        [DllImport("user32.dll")] internal static extern bool PostMessageW(IntPtr w,int msg,IntPtr p,IntPtr l);
        readonly NotifyIcon icon;
        readonly Icon artwork;
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem switchItem;
        readonly ToolStripMenuItem large,small;
        readonly ToolStripMenuItem[] strength=new ToolStripMenuItem[3];
        static readonly int[] levels=new int[]{12,20,26};
        readonly Engine engine;
        bool disposing;
        public Tray(string path,int initialLimit){
            CreateHandle(new CreateParams{ Caption=Title });
            IntPtr receiver=Handle;
            engine=new Engine(path,delegate{PostMessageW(receiver,Report,IntPtr.Zero,IntPtr.Zero);});
            engine.Limit=initialLimit;
            artwork=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            menu=new ContextMenuStrip();
            menu.ShowImageMargin=true;
            menu.Items.Add(new ToolStripMenuItem(Language.Pick("Codex Shadow  ·  Tilt","Codex Shadow  ·  弹性倾斜")){ Enabled=false });
            menu.Items.Add(new ToolStripSeparator());
            switchItem=new ToolStripMenuItem();
            switchItem.Click+=delegate{Pause(!engine.Paused);};
            menu.Items.Add(switchItem);
            var sizes=new ToolStripMenuItem(Language.Pick("Arrow size","箭头大小"));
            sizes.ToolTipText=Language.Pick("Applies to all six arrow cursors","同步调整 6 种含箭头的光标");
            large=new ToolStripMenuItem(Language.Pick("Large","大号"));
            small=new ToolStripMenuItem(Language.Pick("Small","小号"));
            large.Click+=delegate{engine.SelectSize(ArrowSize.Large);};
            small.Click+=delegate{engine.SelectSize(ArrowSize.Small);};
            sizes.DropDownItems.Add(large);
            sizes.DropDownItems.Add(small);
            sizes.DropDownOpening+=delegate{UpdateMenu();};
            menu.Items.Add(sizes);
            var group=new ToolStripMenuItem(Language.Pick("Maximum tilt", "最大倾角"));
            string[] captions={Language.Pick("Subtle   12°","轻微　12°"),Language.Pick("Standard   20°","标准　20°"),Language.Pick("Bold   26°","明显　26°")};
            for(int j=0;j<levels.Length;j++){
                int choice=j;
                strength[j]=new ToolStripMenuItem(captions[j]);
                strength[j].Click+=delegate{engine.Limit=levels[choice];UpdateMenu();};
                group.DropDownItems.Add(strength[j]);
            }
            menu.Items.Add(group);
            var click = new ToolStripMenuItem(Language.Pick("Lean left while pressed", "按住时左倾")) {
                CheckOnClick=true, Checked=engine.ClickTilt
            };
            click.CheckedChanged+=delegate{engine.ClickTilt=click.Checked;};
            menu.Items.Add(click);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Language.Pick("Exit and reset tilt", "退出并还原箭头"),null,delegate{Exit();});
            icon=new NotifyIcon{ Icon=artwork, ContextMenuStrip=menu };
            icon.MouseClick+=delegate(object sender,MouseEventArgs args){
                if(args.Button==MouseButtons.Left)Pause(!engine.Paused);
            };
            UpdateMenu();
            icon.Visible=true;
            engine.Start();
        }
        void UpdateMenu(){
            large.Checked=engine.Selected==ArrowSize.Large;
            small.Checked=engine.Selected==ArrowSize.Small;
            switchItem.Text=engine.Paused?Language.Pick("Resume tilt","恢复倾斜"):Language.Pick("Pause tilt","暂停倾斜");
            for(int i=0;i<levels.Length;i++)strength[i].Checked=engine.Limit==levels[i];
            icon.Text="Codex Shadow  ·  "+(engine.Paused
                ? Language.Pick("Click to resume", "倾斜已暂停，单击恢复")
                : engine.Limit+"°\n"+Language.Pick("Click to pause · Right-click for settings","单击暂停，右击设置"));
        }
        void Pause(bool value){engine.Paused=value;UpdateMenu();}
        void Exit(){if(!disposing)Application.ExitThread();}
        protected override void WndProc(ref Message msg){
            if(engine!=null && !disposing){
                if(msg.Msg==Cmd){
                    int code=msg.WParam.ToInt32(),result=1;
                    if(code==1)Pause(true);
                    else if(code==2)Pause(false);
                    else if(code==3)Exit();
                    else if(code==4)result=engine.Paused?2:1;
                    else if(code==5)result=engine.Changes;
                    else if(code==6)result=engine.Current+100;
                    else if(code==7)result=engine.Limit;
                    else if(code==8)result=engine.Samples;
                    else if(code==9)result=engine.Failures;
                    else if(code==10)result=engine.ArrowSamples;
                    else if(code==11)result=100+engine.Left;
                    else if(code==12)result=100+engine.Right;
                    else if(code==13)result=engine.ClickTilt?1:0;
                    else if(code==14)result=(int)engine.Selected;
                    else if(code==15)engine.SelectSize(ArrowSize.Large);
                    else if(code==16)engine.SelectSize(ArrowSize.Small);
                    else if(code==17)result=engine.SizeResult;
                    msg.Result=new IntPtr(result);return;
                }
                if(msg.Msg==Report){
                    if(engine.SelectionError!=null){
                        string message=engine.SelectionError;
                        engine.SelectionError=null;
                        UpdateMenu();
                        icon.ShowBalloonTip(5000,"Codex Shadow",message,ToolTipIcon.Warning);
                    }else if(engine.Paused && engine.Notice==Language.PausedForPerformance){
                        UpdateMenu();
                        icon.ShowBalloonTip(3500,"Codex Shadow",engine.Notice,ToolTipIcon.Info);
                        engine.Notice=null;
                    }else{
                        if(engine.Notice!=null)MessageBox.Show(engine.Notice,"Codex Shadow",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                        Exit();
                    }
                    return;
                }
                if(msg.Msg==0x1A || msg.Msg==0x7E || msg.Msg==0x218)engine.Review=true;
                if(msg.Msg==0x10 || (msg.Msg==0x16 && msg.WParam!=IntPtr.Zero)){Exit();return;}
            }
            base.WndProc(ref msg);
        }
        public void Dispose(){
            if(disposing)return;disposing=true;
            engine.Dispose();
            icon.Visible=false;icon.Dispose();menu.Dispose();artwork.Dispose();
            DestroyHandle();
        }
    }

    internal static class Program {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowW(string name,string title);
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SendMessageTimeoutW(IntPtr w,int m,IntPtr p,IntPtr l,uint flags,uint ms,out IntPtr r);
        [STAThread] static int Main(string[] args){
            Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
            string command=args.Length==0?"":args[0].ToLowerInvariant();
            int code=command=="--pause"?1:command=="--stop"?3:command=="--status"?4:
                command=="--size=large"?15:command=="--size=small"?16:2;
            IntPtr other=FindWindowW(null,Tray.Title);
            if(other!=IntPtr.Zero){
                IntPtr reply;
                if(SendMessageTimeoutW(other,Tray.Cmd,new IntPtr(code),IntPtr.Zero,2,1000,out reply)==IntPtr.Zero)return 5;
                if(code==15 || code==16){
                    int desired=code==15 ? (int)ArrowSize.Large : (int)ArrowSize.Small;
                    for(int i=0;i<50;i++){
                        Thread.Sleep(30);
                        if(SendMessageTimeoutW(other,Tray.Cmd,new IntPtr(17),IntPtr.Zero,2,500,out reply)==IntPtr.Zero)return 5;
                        if(reply.ToInt32()<0)return 6;
                        if(reply.ToInt32()==desired)return 0;
                    }
                    return 6;
                }
                return code==4?reply.ToInt32():0;
            }
            if(code==4 || code==1)return 0;
            bool unique;
            using(var only=new Mutex(false,@"Local\CodexShadow_B2_Tilt_742D891C",out unique)){
                if(!unique)return 0;
                try{
                    string path=Native.ConfiguredArrow();
                    var selected=Arrows.Identify(path);
                    if(selected==ArrowSize.Unknown){
                        if(code!=3)MessageBox.Show(Language.Pick(
                            "Apply the Codex Shadow cursors with Setup.exe, then open CodexTilt again.",
                            "请先用 Setup.exe 应用 Codex Shadow 光标，再打开 CodexTilt。"),"Codex Shadow");
                        return 2;
                    }
                    if(code==15 || code==16) {
                        Arrows.Select(code==15 ? ArrowSize.Large : ArrowSize.Small);
                        return 0;
                    }
                    if(code==3){
                        // Explicit recovery if the previous process was force-terminated mid-motion.
                        using(var b=new Frames(Native.GetSystemMetrics(13),selected)){b.Last=1;b.Show(0);}
                        return 0;
                    }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    int initialLimit=command=="--limit=26"?26:command=="--limit=12"?12:20;
                    using(var tray=new Tray(path,initialLimit)){Application.Run();}
                    return 0;
                }catch(Exception e){
                    MessageBox.Show(Language.Pick("Could not start tilt. ","无法启用倾斜。")+e.Message,"Codex Shadow",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                    return 1;
                }
            }
        }
    }
}
