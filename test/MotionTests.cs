using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
namespace CodexTilt {
 internal static class Tests {
   [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr proc,int flag);
   [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadImageW(IntPtr i,string name,int kind,int w,int h,int flags);
   [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr image,int w,int h,int step,IntPtr brush,int flags);
   [StructLayout(LayoutKind.Sequential)]
   struct Info { public int isIcon,x,y; public IntPtr mask,color; }
   [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr c,out Info info);
   [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
   [DllImport("gdi32.dll")] static extern int GetBitmapBits(IntPtr b,int n,byte[] data);
   static void Assert(bool t,string name){if(!t)throw new Exception(name);}
   static string Read(IntPtr cur,int n,out int x,out int y){
      Info ii;
      Assert(GetIconInfo(cur,out ii),"GetIconInfo");
      try {
         Assert(ii.isIcon==0,"Expected cursor");
         x=ii.x;y=ii.y;
         byte[] pixels=new byte[n*n*4];
         Assert(GetBitmapBits(ii.color,pixels.Length,pixels)==pixels.Length,"Size mismatch");
         using(var h=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(h.ComputeHash(pixels));
      }finally{DeleteObject(ii.mask);DeleteObject(ii.color);}
   }
   static void Verify(Frames bank,string path){
       int n=bank.Size,px,py,mx,my;
       IntPtr original=LoadImageW(IntPtr.Zero,path,2,n,n,16);
       string originalHash=Read(original,n,out px,out py);
       Native.DestroyCursor(original);
       var set=new HashSet<string>();
       for(int a=-Frames.Max;a<=Frames.Max;a++){
          IntPtr p=Native.CopyIcon(bank.At(a));
          string h=Read(p,n,out mx,out my);
          Native.DestroyCursor(p);
          Assert(mx==px && my==py,"Hotspot shifted at "+a);
          Assert(h==Read(bank.At(a),n,out mx,out my),"Copy changed pixels");
          if(a==0)Assert(h==originalHash,"Different neutral cursor "+n);
          set.Add(h);
       }
       Assert(set.Count==53,"Duplicate frames");
       Console.WriteLine(n+"px: "+set.Count+" distinct frames. Hotspot "+px+","+py+", neutral matches.");
   }
   static int TestMotion(int fps,double speed){
       var spring=new Spring();
       double dt=1.0/fps;
       for(int i=0;i<fps/2;i++)spring.Step(speed*dt,dt,20);
       int right=spring.Value;
       for(int i=0;i<fps/2;i++)spring.Step(-speed*dt,dt,20);
       int left=spring.Value;
       Assert(right>0 && left==-right && right<=20,"Direction/limit");
       int settled=0;
       for(int i=0;i<fps/2;i++)if(spring.Step(0,dt,20)!=0)settled=i+1;
       Assert(spring.Value==0 && settled*dt<.33,"Return duration");
       Console.WriteLine("At "+fps+" Hz speed "+speed+": +/-"+right+" deg; stays centered from "+(int)Math.Round(settled*dt*1000)+" ms.");
       return right;
   }
   static double Percentile(List<double> samples,double frac){
       samples.Sort();return samples[(int)Math.Ceiling(frac*(samples.Count-1))];
   }
   static void TestClick() {
       var press=new PressFeedback();
       Assert(press.Step(0,false,0,20)==0,"Initial rest");
       Assert(press.Step(.02,true,0,20)==0 && press.Active,"Begin at rest");
       Assert(press.Step(.04,true,0,20)==-3,"Press transition");
       Assert(press.Step(.07,true,0,20)==-6 && !press.Active,"Left click peak");
       Assert(press.Step(.25,true,20,20)==-6,"No timer-based return");
       Assert(press.Step(5.0,true,-26,26)==-6,"Long drag locks the angle");
       Assert(press.Step(12.0,true,26,26)==-6,"Direction change while held");
       Assert(press.Step(12.1,false,0,26)==-6 && press.Active,"Release starts return");
       Assert(press.Step(12.16,false,0,26)==-3,"Release midpoint");
       Assert(press.Step(12.23,false,0,26)==0 && !press.Active,"Return complete");
       Assert(press.Step(12.30,false,18,26)==18,"Movement resumes");
       press.Reset();
       press.Step(13,true,0,20);
       Assert(press.Step(13.02,true,0,20)==-3,"Short click");
       Assert(press.Step(13.021,false,0,20)==-3,"No jump on early release");
       press.Step(13.05,false,0,20);
       press.Step(13.06,true,0,20);
       Assert(press.Step(13.11,true,0,20)==-6,"Re-press during return");
       press.Reset();
       Assert(!press.Active && !press.Held && press.Step(14,false,0,20)==0,"No stale state");
       foreach(int fps in new int[]{60,120,165}){
           press.Reset();
           int min=0, final=0;
           for(int j=0;j<=fps;j++){
               double t=(double)j/fps;
               final=press.Step(t,t>.01 && t<.7,0,26);
               min=Math.Min(final,min);
               Assert(final<=0 && final>=-6,"Bounded angle");
               if(t>.08 && t<.7)Assert(final==-6,"Continuous hold");
               if(t>.86)Assert(final==0,"Release settles");
           }
           Assert(min==-6 && final==0 && !press.Active,"Click at "+fps+" Hz");
       }
       Console.WriteLine("Click passed: -6 degrees, holds until release, 120ms return, drag, re-press and pause.");
   }
   static void TestCursorPolling() {
       var ci=new Native.CursorInfo{size=Native.InfoSize};
       int success=0;
       for(int i=0;i<256;i++){
           if(Native.GetCursorInfo(ref ci))success++;
       }
       Console.WriteLine("Consecutive Windows cursor samples: "+success+"/256");
       Assert(success==256,"Repeated GetCursorInfo failed on a reused structure.");
   }
   static void Benchmark(int n,bool live,ArrowSize style) {
       var ci=new Native.CursorInfo{size=Native.InfoSize};
       Assert(Native.GetCursorInfo(ref ci),"Cursor sample before benchmark");
       var handle=Native.LoadCursorW(IntPtr.Zero,new IntPtr(Native.Normal));
       Console.WriteLine("System size "+n+" dpi "+Native.GetDpiForSystem()+", foreground arrow="+(handle==ci.handle)+", flags="+ci.flags);
       int px,py; string baseline=Read(handle,n,out px,out py);
       using(var clock=new Clock())using(var bank=new Frames(n,style)){
          if(live)Assert(baseline==Read(bank.At(0),n,out px,out py),"Different current cursor, skipped.");
          var process=Process.GetCurrentProcess();
          var changes=new List<double>(480);var gaps=new List<double>(480);
          var spring=new Spring();
          int users=GetGuiResources(process.Handle,1),gdis=GetGuiResources(process.Handle,0);
          long start=Stopwatch.GetTimestamp(),last=start;
          int count=0;
          double cpu=process.TotalProcessorTime.TotalMilliseconds;
          try{
             for(int i=0;i<300;i++){
                long t=Stopwatch.GetTimestamp();
                double dt=(t-last)*Native.Tick;last=t;
                if(i>0)gaps.Add(dt*1000);
                Assert(Native.GetCursorInfo(ref ci),"Cursor sample during benchmark");
                double dx=i<270 ? (int)Math.Round(16*Math.Sin((i+4)*Math.PI/16)):0;
                int f=spring.Step(dx,dt,20);
                if(bank.Last!=f){
                   long begin=Stopwatch.GetTimestamp();
                   if(live)bank.Show(f);
                   else {IntPtr h=Native.CopyIcon(bank.At(f));Native.DestroyCursor(h);bank.Last=f;}
                   changes.Add((Stopwatch.GetTimestamp()-begin)*Native.Tick*1000);count++;
                }
                if(i==14 || i==32){
                  if(live){
                   var arrow=Native.LoadCursorW(IntPtr.Zero,new IntPtr(Native.Normal));
                   Assert(Read(arrow,n,out px,out py)==Read(bank.At(f),n,out px,out py),"Live mismatch at "+f);
                   Assert(arrow==handle,"Unexpected handle change");
                  }
                }
                clock.Delay(1.0/120-(Stopwatch.GetTimestamp()-t)*Native.Tick);
             }
          } finally{if(live)bank.Show(0);}
          double total=(Stopwatch.GetTimestamp()-start)*Native.Tick;
          double cpuDiff=process.TotalProcessorTime.TotalMilliseconds-cpu;
          Console.WriteLine("Live="+live+", precise="+clock.Precise+", frames changed="+count+", duration="+total.ToString("0.000")+"s, CPU ms="+cpuDiff.ToString("0.0"));
          Console.WriteLine("Change latency ms: p50={0:F4}, p95={1:F4}, p99={2:F4}, worst={3:F4}",Percentile(changes,.5),Percentile(changes,.95),Percentile(changes,.99),Percentile(changes,1));
          Console.WriteLine("Update interval ms: p50={0:F2}, p95={1:F2}, p99={2:F2}, worst={3:F2}",Percentile(gaps,.5),Percentile(gaps,.95),Percentile(gaps,.99),Percentile(gaps,1));
          Console.WriteLine("USER and GDI resource delta: "+(GetGuiResources(process.Handle,1)-users)+" / "+(GetGuiResources(process.Handle,0)-gdis));
          if(live)Assert(baseline==Read(handle,n,out px,out py),"Did not restore");
       }
   }
   public static int Main(string[] args){
      try{
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
        bool live=args.Length==1 && args[0]=="--live";
        var active=live?Arrows.Identify(Native.ConfiguredArrow()):ArrowSize.Large;
        Assert(active!=ArrowSize.Unknown,"A live test requires the matching arrow.");
        TestCursorPolling();
        TestClick();
        if(!live){
           foreach(var style in new[]{ArrowSize.Large,ArrowSize.Small}){
             string path=System.IO.Path.GetFullPath(System.IO.Path.Combine("cursors",Slots.FileName(0,style)));
             Assert(Arrows.Identify(path)==style,"Static arrow mismatch: "+style);
             Console.WriteLine("Checking "+style);
             foreach(int n in new int[]{32,40,48,56,64,72,80,96,112,128})using(var b=new Frames(n,style))Verify(b,path);
           }
           foreach(int fps in new int[]{60,120,165}){
             int slow=TestMotion(fps,250),fast=TestMotion(fps,1800);Assert(slow<fast,"Speed response");
           }
        }
        Benchmark(Native.GetSystemMetrics(13),live,active);
        return 0;
      }catch(Exception e){Console.Error.WriteLine(e.ToString());return 1;}
   }
 }
}
