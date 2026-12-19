using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
partial class Tray {
    async void Exercise(){
        await System.Threading.Tasks.Task.Delay(3000);
        OpenPanel();
        var d=Primary();
        if(d==null||d.Last==null&&!d.Suspect)throw new Exception("Expected live hardware");
        SavePanelSnapshot("wireless");
        var then=d.Success;
        Wake(this,EventArgs.Empty);
        await System.Threading.Tasks.Task.Delay(4000);
        Log("simulated resume fresh="+(d.Success>then));
        bool wired=false;
        for(int i=0;i<300;i++){
            await System.Threading.Tasks.Task.Delay(1000);
            var current=Primary();
            if(current==null)continue;
            if(current.Port.Usb){
                wired=true;
                if(current.Suspect)SavePanelSnapshot("unconfirmed");
                else if(current.Live(DateTime.UtcNow,O))SavePanelSnapshot("charging");
            }else if(wired&&current.Live(DateTime.UtcNow,O)){
                SavePanelSnapshot("returned");break;
            }
            if(File.Exists(@"build\end-smoke.tmp"))break;
        }
        Hide();Toggle();
        if(!engine.Paused)throw new Exception("pause");
        Toggle();await System.Threading.Tasks.Task.Delay(2500);
        UpdateNow();await System.Threading.Tasks.Task.Delay(2500);
        Log("smoke pause resume refresh "+Primary().Quality(DateTime.UtcNow,O));Quit();
    }
    void SavePanelSnapshot(string id){
        var path=Path.GetFullPath(@"build\rs7-"+id+".png");
        if(File.Exists(path))return;
        Render();
        using(var shot=new Bitmap(Width,Height)){
            DrawToBitmap(shot,new Rectangle(Point.Empty,Size));
            shot.Save(path,ImageFormat.Png);
        }
    }
    [STAThread]public static void RunSmoke(){
        bool first;
        using(var mutex=new System.Threading.Mutex(true,"PeripheralBatteryTray",out first)){
            if(!first)throw new Exception("Monitor already running");
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var app=new Tray()){
                app.Pulse();app.Exercise();Application.Run();
            }
        }
    }
}
class HardwareSmoke {
    [STAThread]static void Main(){Tray.RunSmoke();}
}
