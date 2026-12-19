using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Tray {
    public static void VerifyPresentation(){
        // This harness never starts the timer or opens hardware.
        Root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        LogFile=Path.Combine(Root,"test.log");Settings=Path.Combine(Root,"prefs.json");
        using(var app=new Tray()){
            app.ticker.Stop();
            app.engine.Discover=()=>new List<Endpoint>();
            app.engine.Stop.Cancel();
            app.Opacity=0;app.Show();
            var now=DateTime.UtcNow;
            var e=new Endpoint{Id="DEMO1234",Path=@"\\?\hid#vid_a8a4&pid_2255&mi_02#demo",Usb=true,Page=65281,Usage=16,Input=65,Output=65};
            var device=new Device{Port=e,Present=true};
            app.engine.All[e.Id]=device;
            app.O.Names[e.Id]="Smailwolf RS7";
            device.Apply(new Sample{Percent=68,Charging=true},now.AddSeconds(-40),app.O,"");
            device.FlagOnly(new Sample{Percent=100,Charging=true},now,app.O);
            foreach(bool en in new[]{false,true}){
                app.O.English=en;app.O.Theme=en?1:2;
                app.Setup();app.Render();
                if(app.FormBorderStyle!=FormBorderStyle.None||app.Controls.OfType<GlyphButton>().Count()!=4||
                    app.Controls.OfType<GlyphButton>().Any(b=>string.IsNullOrEmpty(b.AccessibleName)))throw new Exception("Icon accessibility");
                var text=app.tiles[device].AccessibleName;
                if(text.Contains("68%")||app.Level(device)!="?"||!text.Contains("100%")||!text.Contains(en?"Charging":"Carregando")||!text.Contains(en?"unconfirmed":"não confirmado"))throw new Exception("Unconfirmed state");
                using(var shot=new Bitmap(app.Width,app.Height)){
                    app.DrawToBitmap(shot,app.ClientRectangle);
                    if(shot.GetPixel(100,100).ToArgb()==app.BackColor.ToArgb())throw new Exception("Empty panel");
                    shot.Save(Path.GetFullPath(en?@"build\preview-en.png":@"build\preview-pt.png"),ImageFormat.Png);
                }
            }
            app.Toggle();app.Render();
            if(!app.engine.Paused||((GlyphButton)app.pause).Symbol!="play")throw new Exception("Pause icon");
            app.Toggle();app.Render();
            if(app.engine.Paused||((GlyphButton)app.pause).Symbol!="pause")throw new Exception("Resume icon");
            app.Quit();
        }
        File.Delete(LogFile);Directory.Delete(Root);
        Console.WriteLine("PASS: panel, buttons, English, Portuguese, light, dark, pause/resume");
    }
}
class Presentation {
    [STAThread]static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{Tray.VerifyPresentation();}
        catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
    }
}
