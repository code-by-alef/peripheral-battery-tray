using System;
using System.Diagnostics;
using System.Threading;
class Probe {
    static int Main(string[] args){
        bool first;
        using(var m=new Mutex(true,"PeripheralBatteryTray",out first)){
            if(!first || Process.GetProcessesByName("areyoulowbattery").Length>0 && args.Length>0)return 2;
            foreach(var e in Hid.Find()){
                Console.WriteLine("{0} MI_02 {1:X4}:{2:X2} IN={3} OUT={4} allowed={5}",e.Usb?"USB":"RF",e.Page,e.Usage,e.Input,e.Output,e.Allowed);
                if(args.Length==1 && args[0]=="--read" && e.Allowed){
                    try {var s=new Hid().Query(e,CancellationToken.None);Console.WriteLine("{0:o} {1}% flag={2}",DateTime.UtcNow,s.Percent,s.Charging);}
                    catch(Exception x){Console.WriteLine(x.Message);return 1;}
                }
            }
        }
        return 0;
    }
}
