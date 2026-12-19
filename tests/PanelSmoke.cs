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
        foreach(var port in engine.All.Values)O.Names[port.Port.Id]="Smailwolf RS7";
        layout=null;Render();
        using(var b=new Bitmap(Width,Height)){
            DrawToBitmap(b,new Rectangle(Point.Empty,Size));
            b.Save(Path.GetFullPath(@"build\panel.png"),ImageFormat.Png);
        }
        // Simulation is opt-in during hardware acceptance.
        if(Environment.GetEnvironmentVariable("PBT_SIMULATE")=="yes")Simulate();
        await System.Threading.Tasks.Task.Delay(310000);
        if(Primary()!=null&&Primary().Live(DateTime.UtcNow,O)){
            using(var shot=new Bitmap(Width,Height)){
                DrawToBitmap(shot,new Rectangle(Point.Empty,Size));
                shot.Save(Path.GetFullPath(@"build\wireless.png"),ImageFormat.Png);
            }
        }
        Hide();Toggle();
        if(!engine.Paused)throw new Exception("pause");
        Toggle();await System.Threading.Tasks.Task.Delay(2500);
        UpdateNow();await System.Threading.Tasks.Task.Delay(2500);
        Log("smoke pause resume refresh "+Primary().Quality(DateTime.UtcNow,O));Quit();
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
