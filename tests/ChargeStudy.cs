using System;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using Microsoft.Win32.SafeHandles;

// Optional standalone hardware study. Never linked into the tray executable.
sealed partial class Hid {
    static void Note(string s){Console.WriteLine(DateTime.UtcNow.ToString("o")+" "+s);}
    static void ReadOnly(Endpoint port,CancellationToken token){
        try{
            using(var f=Open(port.Path,0x80000000)){
                if(!Describe(port.Path,f).Allowed)return;
                int count=0;
                try{
                    while(!token.IsCancellationRequested){
                        byte[] b=new byte[65];
                        try{Transfer(f,b,false,3000,token);}
                        catch(TimeoutException){continue;}
                        if(b[0]!=0||b[1]!=170)continue;
                        if(b[2]==250&&b[3]==174){
                            count++;Note("RF heartbeat candidate="+b[10]);
                        }
                    }
                }finally{Note("passive RF heartbeats="+count);}
            }
        }catch(OperationCanceledException){}catch(Exception ex){Note("passive RF "+ex.GetType().Name);}
    }
    static void Observe(Endpoint port){
        using(var f=Open(port.Path,0xc0000000)){
            if(!Describe(port.Path,f).Allowed||!HidD_FlushQueue(f))throw new Exception("Descriptor");
            var clock=Stopwatch.StartNew();
            int sent=0,replies=0,push=0,other=0;
            try{
                while(clock.Elapsed.TotalSeconds<240){
                    if(clock.Elapsed.TotalSeconds>=sent*15){
                        Transfer(f,Request(),true,400,CancellationToken.None);sent++;
                    }
                    var b=new byte[65];
                    int remaining=(int)Math.Max(1,sent*15000-clock.ElapsedMilliseconds);
                    try{Transfer(f,b,false,remaining,CancellationToken.None);}
                    catch(TimeoutException){continue;}
                    if(b[0]!=0||b[1]!=170){
                        if(++other<=12)Note("USB alternate header="+BitConverter.ToString(b,0,4));
                        continue;
                    }
                    if(b[2]==48&&b[3]==165){
                        replies++;
                        var value=Sample.Parse(b,true);
                        Note("USB "+(value==null?"invalid":value.Percent+"% charging="+value.Charging)+
                            " nonzero payload bytes after flag="+b.Skip(11).Count(x=>x!=0));
                    }else if(b[2]==250&&b[3]==174){
                        push++;Note("USB heartbeat candidate="+b[10]);
                    }else{
                        // Only compare the published heartbeat offset, never accept an unknown subtype.
                        if(b[2]==250&&b[3]==165)Note("USB FA A5 index9="+b[10]+" (unvalidated)");
                        if(++other<=12)Note("USB other header="+BitConverter.ToString(b,1,3));
                    }
                }
            }finally{Note("USB duration="+(int)clock.Elapsed.TotalSeconds+"s queries="+sent+" replies="+replies+" heartbeats="+push+" other="+other);}
        }
    }
    static int Main(string[] args){
        bool first;
        using(var mutex=new Mutex(true,"PeripheralBatteryTray",out first)){
            if(!first||args.Length!=1||args[0]!="--study"||Process.GetProcessesByName("areyoulowbattery").Any())return 2;
            var rf=Find().Single(p=>p.Allowed&&!p.Usb);
            var hid=new Hid();
            if(!Find().Any(p=>p.Usb))Note("RF before="+hid.Query(rf,CancellationToken.None).Percent);
            var timer=Stopwatch.StartNew();
            Endpoint usb=null;
            while(timer.Elapsed.TotalSeconds<180){
                usb=Find().SingleOrDefault(p=>p.Allowed&&p.Usb);
                if(usb!=null)break;
                Thread.Sleep(800);
            }
            if(usb==null)return 3;
            using(var stop=new CancellationTokenSource()){
                var reader=new Thread(()=>ReadOnly(rf,stop.Token)){IsBackground=true};reader.Start();
                try{Observe(usb);}catch(Exception ex){Note("USB ended "+ex.GetType().Name);}
                finally{stop.Cancel();reader.Join(5000);}
            }
            for(int i=0;i<30;i++){
                if(!Find().Any(e=>e.Usb)){
                    try{
                        Note("RF after="+hid.Query(rf,CancellationToken.None).Percent);
                        if(i>0)break;
                    }catch(Exception){Note("RF waiting");}
                }
                Thread.Sleep(3000);
            }
            return 0;
        }
    }
}
