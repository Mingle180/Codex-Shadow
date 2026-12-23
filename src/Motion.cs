using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace CodexTilt {
    internal static class Native {
        public const int Normal = 32512;
        [StructLayout(LayoutKind.Sequential)]
        public struct CursorInfo { public int size, flags; public IntPtr handle; public int x,y; }
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
        [DllImport("user32.dll")] public static extern int GetDpiForSystem();
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int button);
        // GetAsyncKeyState reports physical buttons. SM_SWAPBUTTON selects the user's primary one.
        public static bool PrimaryDown(bool swapped) {
            return GetAsyncKeyState(swapped ? 2 : 1) < 0;
        }
        [DllImport("user32.dll", EntryPoint="GetCursorInfo", ExactSpelling=true, SetLastError=true)]
        private static extern bool ReadCursorInfo(ref CursorInfo ci);
        public static bool GetCursorInfo(ref CursorInfo ci) {
            // Windows can overwrite cbSize, even on a successful call. Reuse the
            // buffer, but always initialise this input immediately before polling.
            ci.size=InfoSize;
            return ReadCursorInfo(ref ci);
        }
        [DllImport("user32.dll")] public static extern IntPtr LoadCursorW(IntPtr instance, IntPtr id);
        [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr CreateIconFromResourceEx(
            IntPtr data, int length, bool isIcon, int version, int cx, int cy, int flags);
        [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr CopyIcon(IntPtr cursor);
        [DllImport("user32.dll", SetLastError=true)] public static extern bool SetSystemCursor(IntPtr cursor, int id);
        [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr cursor);
        [DllImport("kernel32.dll", SetLastError=true)] public static extern IntPtr CreateWaitableTimerExW(
            IntPtr attr, IntPtr name, uint flags, uint access);
        [DllImport("kernel32.dll")] public static extern bool SetWaitableTimer(
            IntPtr timer, ref long time, int period, IntPtr callback, IntPtr arg, bool wake);
        [DllImport("kernel32.dll")] public static extern uint WaitForSingleObject(IntPtr h, uint timeout);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr handle);
        public static readonly int InfoSize=Marshal.SizeOf(typeof(CursorInfo));
        public static readonly double Tick=1.0/Stopwatch.Frequency;
        public static string ConfiguredArrow() {
            using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
                return k==null ? null : k.GetValue("Arrow") as string;
        }
        public static bool ExpectedFile(string path) {
            if(string.IsNullOrEmpty(path) || !File.Exists(path))return false;
            using(var hash=System.Security.Cryptography.SHA256.Create())
            using(var f=File.OpenRead(path))
                return BitConverter.ToString(hash.ComputeHash(f)).Replace("-","")==
                       "0427B9CD08AA092C865E97731D08B3111DC01AF0747F81C0761902700E4568ED";
        }
    }

    // The cache is immutable. Only a private copy is consumed by SetSystemCursor.
    internal sealed class Frames : IDisposable {
        internal const int Max=26;
        private readonly IntPtr[] handles=new IntPtr[Max*2+1];
        internal readonly int Size, ImageSize;
        internal int Last;
        internal int Changes;
        internal IntPtr At(int angle){return handles[angle+Max];}
        public Frames(int size) {
            Size=size;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("tilt.frames"))
            using(var rd=new BinaryReader(stream)){
                if(rd.ReadInt32()!=0x544c4954 || rd.ReadInt32()!=Max)throw new InvalidDataException();
                int count=rd.ReadInt32(),best=int.MaxValue,blockSize=0,packedSize=0;
                long position=0;
                for(int k=0;k<count;k++){
                    int n=rd.ReadInt32(),stride=rd.ReadInt32(),packed=rd.ReadInt32();
                    if(Math.Abs(n-size)<best){
                        best=Math.Abs(n-size);ImageSize=n;
                        blockSize=stride;packedSize=packed;position=stream.Position;
                    }
                    stream.Position+=packed;
                }
                if(size<24 || size>144 || blockSize<44)throw new InvalidDataException(Language.Pick("Unsupported cursor size.","当前指针尺寸不受支持。"));
                stream.Position=position;
                byte[] all=new byte[blockSize*handles.Length];
                using(var gzip=new GZipStream(new MemoryStream(rd.ReadBytes(packedSize)),CompressionMode.Decompress)){
                    int got=0;
                    while(got<all.Length){
                        int n=gzip.Read(all,got,all.Length-got);
                        if(n<=0) throw new EndOfStreamException();
                        got+=n;
                    }
                }
                var pin=GCHandle.Alloc(all,GCHandleType.Pinned);
                try{
                    for(int i=0;i<handles.Length;i++){
                        handles[i]=Native.CreateIconFromResourceEx(IntPtr.Add(pin.AddrOfPinnedObject(),i*blockSize),
                            blockSize,false,0x30000,size,size,0);
                        if(handles[i]==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
                    }
                }catch{Dispose();throw;}finally{pin.Free();}
            }
        }
        public void Show(int angle) {
            if(angle==Last)return;
            IntPtr temp=Native.CopyIcon(At(angle));
            if(temp==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
            if(!Native.SetSystemCursor(temp,Native.Normal))throw new Win32Exception(Marshal.GetLastWin32Error());
            Last=angle;
            Changes++;
        }
        public void Dispose(){
            for(int i=0;i<handles.Length;i++){
                if(handles[i]!=IntPtr.Zero)Native.DestroyCursor(handles[i]);
                handles[i]=IntPtr.Zero;
            }
        }
    }

    // Solve a damped spring analytically so the motion is stable across refresh rates.
    // Positive canvas angles point clockwise. Only the appearance follows the spring.
    internal sealed class Spring {
        double angle,omega,velocity;
        int frame;
        internal int Value {get{return frame;}}
        internal bool Moving {get{return frame!=0 || Math.Abs(omega)>4 || Math.Abs(velocity)>24;}}
        internal void Reset(){angle=omega=velocity=0;frame=0;}
        internal int Step(double dx,double dt,int limit) {
            if(dt<=0)return frame;
            if(dt>.115 || Math.Abs(dx)>600){Reset();return 0;}
            double speed=Math.Max(-3400.0,Math.Min(3400.0,dx/dt));
            velocity+=(speed-velocity)*(1-Math.Exp(-dt/.014));
            double abs=Math.Abs(velocity);
            double target=(abs<=26)?0:Math.Sign(velocity)*limit*Math.Tanh((abs-26)/800.0);
            const double decay=25.5, damped=28.5;
            double error=angle-target, b=(omega+decay*error)/damped;
            double c=Math.Cos(damped*dt),s=Math.Sin(damped*dt),k=Math.Exp(-decay*dt);
            double offset=error*c+b*s;
            angle=target+k*offset;
            omega=k*(damped*(b*c-error*s)-decay*offset);
            if(angle>limit){angle=limit;omega=Math.Min(0,omega);}
            if(angle< -limit){angle=-limit;omega=Math.Max(0,omega);}
            if(target==0 && Math.Abs(angle)<.32 && Math.Abs(omega)<9){angle=omega=0;}
            bool settled=Math.Abs(omega)<.4 && Math.Abs(angle-target)<.01;
            if(Math.Abs(frame-angle)>.62 || Math.Abs(frame)>limit || settled)
                frame=(int)Math.Round(settled ? target : angle);
            return frame;
        }
    }

    // A primary press takes over the arrow while it is held. Only the release
    // starts the return, even if the mouse is moving during a long drag.
    internal sealed class PressFeedback {
        internal const double InSeconds=.040, OutSeconds=.120;
        internal const int Degrees=6;
        bool down, transition;
        double start, origin, displayed;
        internal bool Active { get { return transition; } }
        internal bool Held { get { return down; } }
        internal void Reset() {
            down=transition=false;
            displayed=origin=start=0;
        }
        internal int Step(double now,bool isDown,int movement,int limit) {
            if(isDown!=down){
                down=isDown;
                transition=true;
                start=now;
                origin=displayed;
            }
            double target=down ? -Degrees : movement;
            if(transition) {
                double t=Math.Max(0,(now-start)/(down ? InSeconds : OutSeconds));
                if(t>=1)transition=false;
                else target=origin+(target-origin)*t*t*(3-2*t);
            }
            displayed=Math.Max(-limit,Math.Min(limit,target));
            return (int)Math.Round(displayed);
        }
    }

    // One-shot waits only while animating. No system-wide timer resolution change.
    internal sealed class Clock : IDisposable {
        IntPtr timer=Native.CreateWaitableTimerExW(IntPtr.Zero,IntPtr.Zero,2,0x00100002);
        internal bool Precise {get{return timer!=IntPtr.Zero;}}
        internal void Delay(double seconds) {
            if(seconds<=0)return;
            if(timer!=IntPtr.Zero){
                long due=-(long)Math.Max(1,seconds*10000000.0);
                if(Native.SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false)){
                    Native.WaitForSingleObject(timer,24);return;
                }
            }
            Thread.Sleep(Math.Max(1,(int)Math.Round(seconds*1000)));
        }
        public void Dispose(){if(timer!=IntPtr.Zero)Native.CloseHandle(timer);timer=IntPtr.Zero;}
    }
}
