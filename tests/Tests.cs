using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

class Fake : ITransport {
    public int Calls;
    public ManualResetEvent Gate=new ManualResetEvent(false);
    public Sample Query(Endpoint e,CancellationToken c){
        Interlocked.Increment(ref Calls);
        if(e.Id=="A"){
            WaitHandle.WaitAny(new WaitHandle[]{Gate,c.WaitHandle},1000);
            c.ThrowIfCancellationRequested();
            throw new TimeoutException("timeout");
        }
        return new Sample{Percent=68};
    }
}
class CableTransport : ITransport {
    public int RfCalls,UsbCalls;
    public Sample Query(Endpoint port,CancellationToken cancel){
        if(port.Usb){
            UsbCalls++;
            return new Sample{Percent=UsbCalls==1?100:70,Charging=true};
        }
        RfCalls++;
        if(RfCalls==2)throw new TimeoutException("timeout");
        return new Sample{Percent=RfCalls==1?62:68};
    }
}
class Tests {
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
    static Sample P(int n){return new Sample{Percent=n};}
    static Endpoint Port(string id){return new Endpoint{Path=@"\\?\hid#vid_a8a5&pid_2255&mi_02#test"+id,Page=65281,Usage=16,Input=65,Output=65,Id=id};}
    static void Until(Func<bool> ready){
        var end=DateTime.Now.AddSeconds(4);
        while(!ready()&&DateTime.Now<end){Application.DoEvents();Thread.Sleep(10);}
        Check(ready(),"worker deadline");
    }
    [STAThread]static void Main(){
        try{Run();}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    }
    static void Run(){
        var frame=new byte[64];
        new byte[]{170,48,165,11,10,1,1,1}.CopyTo(frame,0);
        foreach(byte n in new byte[]{62,68,0,5,10,100}){
            frame[8]=n;
            Check(Sample.Parse(frame).Percent==n,"percent");
            Check(Sample.Parse(new byte[]{0}.Concat(frame).ToArray()).Percent==n,"report");
        }
        Check(Sample.Parse(new byte[10])==null,"short");
        Check(Sample.Parse(new byte[]{1}.Concat(frame).ToArray())==null,"report id");
        frame[9]=1;Check(Sample.Parse(frame).Charging,"charging");
        foreach(int i in new[]{0,1,2,3,4,5,6,7,8,9}){
            byte old=frame[i];frame[i]=255;Check(Sample.Parse(frame)==null,"invalid "+i);frame[i]=old;
        }
        frame[3]=76;frame[8]=62;
        Check(Sample.Parse(frame,true).Charging&&Sample.Parse(frame,true).Percent==62,"USB physical fixture");
        Check(Sample.Parse(frame)==null,"USB on RF");
        frame[8]=100;frame[3]=114;
        Check(Sample.Parse(frame,true).Percent==100,"USB physical 100 fixture");
        frame[1]=250;frame[2]=174;Check(Sample.Parse(frame)==null,"heartbeat");
        var a=Port("A");Check(a.Allowed,"allow");
        foreach(string bad in new[]{"mi_00","mi_01","mi_020"})Check(!Endpoint.Match(a.Path.Replace("mi_02",bad),false),"interface");
        Check(!Endpoint.Match(a.Path.Replace("2255","0000"),false),"pid");
        Check(!Endpoint.Match(a.Path.Replace("a8a5","1111"),false),"vid");
        var o=new Options();var d=new Device{Port=a,Present=true};var now=DateTime.UtcNow;
        d.Apply(P(62),now,o,"");Check(d.Live(now,o),"live");
        Check(!Engine.Ambiguous(a,P(62)),"usb spike");
        d.Invalidate();Check(!d.Live(now,o),"cable");
        d.Apply(null,now.AddSeconds(1),o,"timeout");Check(d.Quality(now,o)=="Cached","cache");
        d.Apply(null,now.AddSeconds(2),o,"timeout");Check(d.Success==now&&d.Quality(now,o)=="Stale","stale");
        Check(d.Quality(now.AddMinutes(11),o)=="Unavailable","ttl");
        d.Apply(P(68),now.AddMinutes(1),o,"");Check(d.Failures==0&&!d.Last.Charging,"recover");
        d.Apply(P(100),now,o,"");Check(!Engine.Ambiguous(a,P(100)),"real 100");
        var alerts=new Alerts();
        Check(string.Join("",new[]{11,10,9,5,4}.Select(n=>alerts.Check(P(n),o)))=="01020","bands");
        Check(new Alerts().Check(P(4),o)==2,"start");
        alerts=new Alerts();Check(string.Join("",new[]{10,11,10}.Select(n=>alerts.Check(P(n),o)))=="100","hysteresis");
        Check(alerts.Check(null,o)==0,"stale");
        alerts.Check(new Sample{Charging=true},o);alerts.Check(new Sample{Charging=true},o);
        Check(alerts.Check(P(10),o)==1,"rearm");
        Check(new Alerts().Check(P(15),new Options{Low=20})==1,"custom");
        var file=Path.GetTempFileName();
        try{
            File.WriteAllText(file,"{");Check(Options.Read(file).Seconds==30,"broken");
            var prefs=new Options{English=true,Seconds=15};prefs.Save(file);
            Check(Options.Read(file).English&&Options.Read(file).Seconds==15,"persist");
            Check(!new Options{Low=5}.Valid()&&!new Options{Seconds=0}.Valid(),"bounds");
        }finally{File.Delete(file);}
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        var fake=new Fake();var badPort=Port("X");badPort.Usage=1;
        var engine=new Engine{Opt=o,Transport=fake,Clock=()=>now,Discover=()=>new List<Endpoint>{a,Port("B"),badPort}};
        engine.Tick();Until(()=>engine.All.Count==3&&engine.All["B"].Last!=null);
        Check(fake.Calls==2&&engine.All["A"].Busy,"isolation and allowlist");
        engine.Tick();engine.Tick();Check(fake.Calls==2,"coalesce");
        fake.Gate.Set();Until(()=>!engine.All["A"].Busy);
        Check(engine.All["A"].Next==now.AddSeconds(30),"backoff");
        engine.Pause(true);now=now.AddMinutes(1);engine.Tick();Check(fake.Calls==2,"pause");
        engine.Pause(false);engine.Tick();Until(()=>fake.Calls==4&&!engine.All["B"].Busy);
        engine.Refresh(true);engine.Tick();Until(()=>fake.Calls==6&&!engine.All["A"].Busy);
        engine.Stop.Cancel();
        try{fake.Query(a,engine.Stop.Token);Check(false,"cancel");}catch(OperationCanceledException){count++;}
        var cable=Port("U");cable.Usb=true;cable.Path=cable.Path.Replace("a8a5","a8a4");
        Check(cable.Allowed,"USB descriptor");
        bool connected=false;
        var wire=new CableTransport();
        var monitor=new Engine{Opt=o,Clock=()=>now,Transport=wire,
            Discover=()=>connected?new List<Endpoint>{a,cable}:new List<Endpoint>{a}};
        monitor.Tick();Until(()=>monitor.All.Count==1&&monitor.All["A"].Last!=null);
        var rf=monitor.All["A"];
        Check(rf.Last.Percent==62,"RF initial");
        var before=rf.Success;
        connected=true;now=now.AddSeconds(1);monitor.Refresh(true);monitor.Tick();
        Until(()=>monitor.All.Count==2&&monitor.All["U"].Suspect);
        var usb=monitor.All["U"];
        Check(rf.Blocked&&rf.Success==before&&usb.Last==null&&usb.Success==DateTime.MinValue,"reject USB jump");
        Check(usb.IsCharging(now,o)&&usb.Failures==0&&usb.Next==now.AddSeconds(5),"charging survives jump");
        Check(!usb.IsCharging(now.AddMinutes(2),o),"flag expires");
        now=now.AddSeconds(5);monitor.Tick();Until(()=>usb.Live(now,o));
        Check(usb.Last.Percent==70&&usb.Last.Charging&&wire.RfCalls==1,"wired precedence");
        var usbTime=usb.Success;
        usb.FlagOnly(new Sample{Percent=100,Charging=true},now.AddSeconds(1),o);
        Check(usb.Last.Percent==70&&usb.Success==usbTime&&!usb.Live(now,o),"preserve wired level age");
        Check(usb.DisplayLevel(now.AddSeconds(1),o,false)==null,"repetition cannot confirm");
        connected=false;now=now.AddSeconds(1);monitor.Refresh(true);monitor.Tick();
        Until(()=>rf.Failures==1);
        Check(usb.Charging==null&&!usb.Suspect,"clear unplugged flag");
        Check(!usb.Live(now,o)&&!rf.Live(now,o)&&rf.Next==now.AddSeconds(4),"handoff retry");
        now=now.AddSeconds(4);monitor.Tick();Until(()=>rf.Live(now,o));
        Check(rf.Last.Percent==68&&!rf.Last.Charging&&rf.Success>before,"automatic return");
        monitor.Discover=()=>new List<Endpoint>();monitor.Refresh(true);monitor.Tick();
        Until(()=>!rf.Present);
        Check(!rf.Live(now,o),"unplugged receiver");
        monitor.Discover=()=>new List<Endpoint>{a};monitor.Refresh(true);monitor.Tick();
        Until(()=>rf.Live(now,o));
        Check(wire.RfCalls==4,"receiver reconnect");
        monitor.Stop.Cancel();
        var full=new Device{Port=cable,Present=true};
        full.Apply(P(98),now,o,"");
        Check(Engine.Ambiguous(cable,P(100)),"prior 98 cannot confirm");
        Check(full.DisplayLevel(now.AddMinutes(12),o,false)==null,"expired full");
        Check(full.DisplayLevel(now,o,false)==98,"fresh USB level");
        Check(full.DisplayLevel(now,o,true)==null,"no paused USB cache");
        Check(!Engine.Ambiguous(cable,P(99))&&!Engine.Ambiguous(cable,P(0)),"direct USB range");
        Check(!Engine.Ambiguous(a,P(100)),"RF accepts full");
        full.Apply(null,now,o,"Timeout");
        Check(full.DisplayLevel(now,o,false)==null,"USB timeout hides old percent");
        full.FlagOnly(new Sample{Percent=100,Charging=true},now,o);
        full.Apply(null,now.AddSeconds(1),o,"Timeout");
        Check(!full.IsCharging(now.AddSeconds(1),o)&&full.Failures==1,"failure clears lightning");
        var ble=new Device{Port=new Endpoint{Ble=true},Present=true};
        ble.Apply(P(60),now,o,"");
        Check(ble.Quality(now,o)=="Live"&&ble.Charging==null,"BLE level without charge");
        var idle=new Device{Port=a,Present=true};
        idle.Apply(P(40),now,o,"");var original=idle.Success;
        foreach(int delay in new[]{30,60,120,120}){
            now=now.AddSeconds(30);
            Check(idle.Apply(null,now,o,"Timeout")==0&&idle.Next==now.AddSeconds(delay),"finite backoff");
        }
        Check(idle.Success==original&&!idle.Live(now,o),"sleep does not refresh cache");
        now=now.AddHours(2);
        Check(idle.Quality(now,o)=="Unavailable","suspend beyond TTL");
        idle.Invalidate();Check(idle.Next<=now,"resume priority");
        Check(idle.Apply(P(4),now,o,"")==2&&idle.Failures==0,"wake low");
        Check(idle.Apply(P(4),now.AddSeconds(30),o,"")==0,"wake dedupe");
        var game=new Options{Game=true};
        Check(game.Period==120,"game finite");
        var lowUsb=new Device{Port=cable,Present=true};
        lowUsb.Apply(P(4),now,o,"");lowUsb.FlagOnly(new Sample{Percent=100,Charging=true},now,o);
        Check(lowUsb.Apply(P(4),now.AddSeconds(30),o,"")==0,"unconfirmed charge cannot rearm");
        Console.WriteLine("PASS: "+count);
    }
}
