using System;
using System.Diagnostics;
using System.Threading;

namespace CodexTilt {
    internal sealed class Engine : IDisposable {
        readonly Thread worker;
        readonly Action signal;
        readonly string path;
        public volatile bool Paused, Review;
        public volatile bool ClickTilt=true;
        public volatile int Limit=20;
        public volatile int Changes, Current;
        public volatile int Samples, Failures, ArrowSamples, Left, Right;
        public volatile string Notice;
        volatile bool stopping;

        public Engine(string arrow,Action notification){
            path=arrow;signal=notification;
            worker=new Thread(Run);
            worker.Name="Codex Shadow tilt";
            worker.IsBackground=true;
        }
        public void Start(){worker.Start();}
        public void Dispose(){
            stopping=true;
            if(worker.IsAlive)worker.Join(1000);
        }
        bool SameArrow(){
            return String.Equals(path,Native.ConfiguredArrow(),StringComparison.OrdinalIgnoreCase);
        }
        void Run(){
            try{
                while(!stopping){
                    int size=Native.GetSystemMetrics(13);
                    using(var bank=new Frames(size)){
                        if(!Track(bank))break;
                    }
                }
            }catch(Exception ex){Notice=Language.Pick("Tilt stopped. ","已停止倾斜。")+ex.Message;}
            finally{if(!stopping)signal();}
        }

        bool Track(Frames bank) {
            IntPtr arrow=Native.LoadCursorW(IntPtr.Zero,new IntPtr(Native.Normal));
            if(arrow==IntPtr.Zero)throw new InvalidOperationException(Language.Pick("Could not read the Windows arrow.","无法读取正常选择指针。"));
            var ci=new Native.CursorInfo{size=Native.InfoSize};
            var spring=new Spring();
            var press=new PressFeedback();
            bool swapped=Native.GetSystemMetrics(23)!=0;
            bool sampled=false,owned=true;
            int lastX=0,expensive=0;
            double last=0,burstUntil=0,conserveUntil=0,nextCheck=0;
            double scale=96.0/Math.Max(96,Native.GetDpiForSystem());
            using(var clock=new Clock()){
                try{
                    while(!stopping){
                        double now=Stopwatch.GetTimestamp()*Native.Tick;
                        if(Review || now>=nextCheck){
                            bool changed=Review;
                            Review=false;
                            nextCheck=now+2;
                            if(!SameArrow() || (changed && !Native.ExpectedFile(path))){
                                owned=false;return false;
                            }
                            if(Native.GetSystemMetrics(13)!=bank.Size){
                                owned=false;return true;
                            }
                            scale=96.0/Math.Max(96,Native.GetDpiForSystem());
                            bool nextSwap=Native.GetSystemMetrics(23)!=0;
                            if(swapped!=nextSwap)press.Reset();
                            swapped=nextSwap;
                        }
                        // No hooks, synthetic mouse events, cursor positioning or transparent windows.
                        bool visible=false;
                        if(!Paused){
                            if(Native.GetCursorInfo(ref ci)){
                                Samples++;
                                visible=ci.flags==1 && ci.handle==arrow;
                                if(visible)ArrowSamples++;
                            }else Failures++;
                        }
                        if(!visible){
                            if(bank.Last!=0 && SameArrow()){bank.Show(0);Current=0;Changes++;}
                            spring.Reset();press.Reset();sampled=false;
                            Thread.Sleep(Paused?85:22);
                            continue;
                        }
                        int dx=sampled ? ci.x-lastX : 0;
                        double dt=sampled ? now-last : 0;
                        sampled=true;lastX=ci.x;last=now;
                        int limit=Limit;
                        bool useClick=ClickTilt;
                        bool pressed=useClick && Native.PrimaryDown(swapped);
                        if(pressed || press.Held){
                            // A drag must not build up a hidden velocity or flick on release.
                            spring.Reset();dx=0;
                        }
                        if(dx!=0)burstUntil=now+.25;
                        int target=spring.Step(dx*scale,dt,limit);
                        if(useClick)target=press.Step(now,pressed,target,limit);
                        else press.Reset();
                        if(target!=bank.Last) {
                            double begin=Stopwatch.GetTimestamp()*Native.Tick;
                            bank.Show(target);
                            Current=target;Changes++;
                            if(target<Left)Left=target;
                            if(target>Right)Right=target;
                            double cost=Stopwatch.GetTimestamp()*Native.Tick-begin;
                            if(cost>.0035)conserveUntil=now+2;
                            expensive=cost>.009 ? expensive+1 : 0;
                            if(expensive>=4){
                                bank.Show(0);Current=0;Changes++;
                                Paused=true;expensive=0;
                                Notice=Language.PausedForPerformance;
                                signal();
                            }
                        }
                        if(now<burstUntil || spring.Moving || press.Active || (bank.Last!=0 && !press.Held)){
                            double budget=(now<conserveUntil?1.0/60:1.0/120);
                            // Never try to catch up with old frames.
                            double remain=budget-(Stopwatch.GetTimestamp()*Native.Tick-now);
                            clock.Delay(Math.Max(.001,remain));
                        }else{
                            Thread.Sleep(ClickTilt?10:16);
                        }
                    }
                    return false;
                }finally{
                    if(owned && bank.Last!=0 && SameArrow())bank.Show(0);
                    Current=0;
                }
            }
        }
    }
}
