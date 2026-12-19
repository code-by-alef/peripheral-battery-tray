using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public sealed class Options {
    public int Seconds=30, Low=10, Critical=5, Theme=0;
    public bool Bluetooth=false,English=false,Sound=false,Game=false;
    public string Primary="";
    public Dictionary<string,string> Names=new Dictionary<string,string>();
    public int Period {get{return Game?Math.Max(120,Seconds):Seconds;}}
    public bool Valid(){return Primary!=null&&Names!=null&&Names.All(pair=>pair.Value!=null&&pair.Value.Length<=25)&& new[]{15,30,60,120}.Contains(Seconds)&&Critical>=1&&Critical<Low&&Low<=95&&Theme>=0&&Theme<=2;}
    public static Options Read(string path){
        try{var o=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(path));if(o.Valid())return o;}catch{}
        return new Options();
    }
    public void Save(string path){
        File.WriteAllText(path+".tmp",new JavaScriptSerializer().Serialize(this));
        if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
    }
}
sealed class Alerts {
    int severity,healthy;
    public int Check(Sample s,Options o){
        if(s==null){healthy=0;return 0;}
        if(s.Charging || s.Percent>o.Low+5){
            if(++healthy>=2)severity=0;
            return 0;
        }
        healthy=0;
        int band=s.Percent<=o.Critical?2:s.Percent<=o.Low?1:0;
        if(band<=severity)return 0;
        return severity=band;
    }
}
sealed class Device {
    public Endpoint Port;
    public DateTime Success,Attempt,Next;
    public int Failures;
    public Sample Last;
    public bool? Charging;
    public DateTime FlagAt;
    public bool CheckInsertion;
    public bool IsCharging(DateTime now,Options o){
        return Present&&!Blocked&&Charging==true&&(now-FlagAt).TotalSeconds<o.Period*2+3;
    }
    public bool Recent(DateTime now){
        return Last!=null&&now>=Success&&(now-Success).TotalMinutes<10;
    }
    public void FlagOnly(Sample report,DateTime now,Options o){
        Suspect=true;Charging=report.Charging;FlagAt=now;
        Error="USB 100% ?";Failures=0;Next=now.AddSeconds(o.Period);
        Alerts.Check(null,o);
    }
    public string Error="";
    public bool Busy,Present,Blocked,Suspect,ReturningToRadio;
    public int Generation;
    public Alerts Alerts=new Alerts();
    public bool Live(DateTime now,Options o){return Present&&!Blocked&&Error==""&&Last!=null&&(now-Success).TotalSeconds<o.Period*2+3;}
    public string Quality(DateTime now,Options o){
        if(!Port.Supported)return "Unsupported";
        if(!Recent(now))return "Unavailable";
        if(Live(now,o))return "Live";
        return !Present||Blocked||Failures>=2||(now-Success).TotalSeconds>=2*o.Period?"Stale":"Cached";
    }
    public int Apply(Sample s,DateTime now,Options o,string reason){
        Suspect=false;
        Charging=s==null||Port.Ble?(bool?)null:s.Charging;
        if(s!=null){
            FlagAt=now;
            Last=s;Success=now;Failures=0;Error="";Next=now.AddSeconds(o.Period);
        }else{
            Error=reason;Failures=Math.Min(30,Failures+1);
            Next=now.AddSeconds(Math.Max(o.Period,30<<Math.Min(2,Failures-1)));
        }
        return Alerts.Check(s,o);
    }
    public void Invalidate(){
        Charging=null;Suspect=false;
        Generation++;Error="Changed";Next=DateTime.MinValue;Failures=0;
    }
}
sealed class Engine {
    public readonly Dictionary<string,Device> All=new Dictionary<string,Device>();
    public Options Opt;
    public ITransport Transport=new Hid();
    public Func<List<Endpoint>> Discover=Hid.Find;
    public List<Endpoint> Bluetooth=new List<Endpoint>();
    public Func<DateTime> Clock=()=>DateTime.UtcNow;
    public Action<Device,int> Changed=(d,n)=>{};
    public Action<string> Log=s=>{};
    public bool Paused,Scanning;
    public string Problem="";
    public readonly CancellationTokenSource Stop=new CancellationTokenSource();
    DateTime scan;
    int revision;
    public void Refresh(bool topology=false){
        if(topology){revision++;foreach(var d in All.Values)d.Invalidate();}
        else foreach(var d in All.Values)if(!d.Busy)d.Next=DateTime.MinValue;
        scan=DateTime.MinValue;
    }
    public void Pause(bool value){Paused=value;Refresh(true);}
    // Continuations run on the WinForms context. Only the native calls use pool threads.
    public async void Tick(){
        if(Scanning||Paused||Stop.IsCancellationRequested)return;
        if(Clock()>=scan){
            Scanning=true;
            int start=revision;
            try{
                var ports=await Task.Run(Discover);
                if(Opt.Bluetooth)ports.AddRange(Bluetooth);
                if(start!=revision||Stop.IsCancellationRequested)return;
                bool usb=ports.Any(e=>e.Usb);
                foreach(var e in ports)if(!All.ContainsKey(e.Id))All[e.Id]=new Device{Port=e};
                foreach(var d in All.Values){
                    bool here=ports.Any(e=>e.Id==d.Port.Id);
                    bool block=usb&&!d.Port.Usb&&!d.Port.Ble;
                    if(here!=d.Present||block!=d.Blocked){
                        d.ReturningToRadio=here&&!block&&!d.Port.Usb&&!d.Port.Ble&&(d.Blocked||!d.Present&&d.Last!=null);
                        d.CheckInsertion=here&&d.Port.Usb&&!d.Present;
                        if(d.CheckInsertion){d.Last=null;d.Success=default(DateTime);}
                        d.Present=here;d.Blocked=block;d.Invalidate();
                        Log((d.Port.Ble?"BLE":d.Port.Usb?"USB":"RF")+" present="+here+" blocked="+block);
                        Changed(d,0);
                    }
                }
                Problem="";scan=Clock().AddSeconds(12);
            }catch(Exception x){Problem=x.Message;Log(Problem);scan=Clock().AddSeconds(10);return;}
            finally{Scanning=false;}
        }
        if(Problem!="")return;
        foreach(var d in All.Values)
            if(d.Present&&!d.Blocked&&d.Port.Supported&&!d.Busy&&Clock()>=d.Next)Read(d);
    }
    public static bool Contradiction(IEnumerable<Device> devices,DateTime now){
        return devices.Any(r=>!r.Port.Ble&&!r.Port.Usb&&r.Recent(now)&&r.Last.Percent<98);
    }
    // Never accept an isolated USB 100. Repeating a suspect report is not corroboration.
    public bool FullPlausible(Device usb,DateTime now){
        if(usb.Recent(now))return usb.Last.Percent>=98;
        var receivers=All.Values.Where(r=>r.Present&&!r.Port.Ble&&!r.Port.Usb).ToList();
        return receivers.Count==1&&All.Values.Count(p=>p.Port.Usb&&p.Present)==1&&
            receivers[0].Recent(now)&&!Contradiction(receivers,now);
    }
    async void Read(Device d){
        d.Busy=true;d.Attempt=Clock();
        var t=Stopwatch.StartNew();
        int generation=d.Generation;
        Sample s=null;string reason="No reply";
        try{s=await Task.Run(()=>Transport.Query(d.Port,Stop.Token));}
        catch(Exception ex){reason=d.Port.Ble?"BLE unavailable":ex.Message;}
        finally{d.Busy=false;}
        if(Stop.IsCancellationRequested||generation!=d.Generation)return;
        var now=Clock();
        int alert=0;
        if(d.Port.Usb&&s!=null&&s.Percent==100&&!FullPlausible(d,now)){
            d.FlagOnly(s,now,Opt);
        }else alert=d.Apply(s,now,Opt,reason);
        if(d.CheckInsertion&&!Opt.Game)d.Next=now.AddSeconds(5);
        d.CheckInsertion=false;
        if(d.ReturningToRadio&&s==null)d.Next=now.AddSeconds(4);
        d.ReturningToRadio=false;
        Log((d.Port.Ble?"BLE GATT ":d.Port.Usb?"USB HID ":"RF HID ")+(s==null?reason:(d.Suspect?"unconfirmed ":"")+s.Percent+"% flag="+s.Charging)+" "+t.ElapsedMilliseconds+"ms errors="+d.Failures+" next="+d.Next.ToString("o"));
        Changed(d,alert);
    }
}
