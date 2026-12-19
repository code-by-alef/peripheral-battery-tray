using System;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyVersion("0.3.0.0")]
[assembly:AssemblyFileVersion("0.3.0.0")]
[assembly:AssemblyProduct("Peripheral Battery Tray")]
[assembly:AssemblyTitle("Peripheral Battery Tray")]
partial class Tray : Form {
    const string Title="Peripheral Battery Tray";
    static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PeripheralBatteryTray");
    static string Settings=Path.Combine(Root,"preferences.json"), LogFile=Path.Combine(Root,"battery.log");
    readonly Engine engine=new Engine();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly System.Windows.Forms.Timer ticker=new System.Windows.Forms.Timer{Interval=1000};
    Options O {get{return engine.Opt;}}
    string L(string pt,string en){return O.English?en:pt;}
    DateTime rescan=DateTime.MaxValue;
    bool quitting;
    string lastIcon;
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")]static extern int GetSystemMetrics(int index);
    static void Log(string line){
        try{
            if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>262144){
                File.Copy(LogFile,LogFile+".old",true);File.Delete(LogFile);
            }
            File.AppendAllText(LogFile,DateTime.UtcNow.ToString("o")+" "+line+Environment.NewLine);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    Device Primary(){
        Device fixedChoice;
        if(O.Primary!=null&&O.Primary!=""&&engine.All.TryGetValue(O.Primary,out fixedChoice)&&(!fixedChoice.Port.Usb||fixedChoice.Present)&&!fixedChoice.Blocked)return fixedChoice;
        return engine.All.Values.OrderByDescending(d=>d.Present&&!d.Blocked).ThenBy(d=>d.Port.Id).FirstOrDefault();
    }
    string NameOf(Device d){
        string name;
        if(d.Port.Usb&&!O.Names.ContainsKey(d.Port.Id))return "YJX USB";
        return O.Names.TryGetValue(d.Port.Id,out name)?name:(d.Port.Ble?"BLE · ":"YJX · ")+d.Port.Id.Substring(0,4);
    }
    string Detail(Device d){
        var now=DateTime.UtcNow;
        bool live=d.Live(now,O)&&!engine.Paused;
        string quality=d.Quality(now,O);
        string state=engine.Paused?L("Pausado","Paused"):!d.Present?L("Ausente","Absent"):d.Blocked?L("RF suspenso","RF held"):
            live?(d.Port.Ble?L("Carga desconhecida","Charge unknown"):d.Last.Charging?L("Carregando","Charging"):d.Port.Usb?L("Cabo • carga incerta","USB • charge unknown"):L("Na bateria","On battery")):
            d.Suspect&&d.IsCharging(now,O)?L("Carregando · nível incerto","Charging · level unknown"):d.Suspect?L("100% não confirmado","100% unconfirmed"):quality=="Unsupported"?L("Sem suporte","Unsupported"):L("Sem leitura atual","No fresh data");
        return (d.Port.Ble?"BLE":d.Port.Usb?"USB-C":"2.4 GHz")+" · "+state+(d.Port.Usb&&!live||d.Last==null?"":" · "+(int)Math.Max(0,(now-d.Success).TotalSeconds)+"s");
    }
    string Level(Device d){
        int? n=d==null?null:d.DisplayLevel(DateTime.UtcNow,O,engine.Paused);
        return n.HasValue?n.Value+"%":"?";
    }
    void PaintTray(){
        var d=Primary();
        bool live=d!=null&&!engine.Paused&&d.Live(DateTime.UtcNow,O);
        string number=engine.Paused?"Ⅱ":live?d.Last.Percent.ToString():"?";
        string hint=d==null?L("Sem dispositivo compatível","No compatible device"):NameOf(d)+" "+Level(d)+"\n"+Detail(d);
        hint=hint.Substring(0,Math.Min(63,hint.Length));
        if(tray.Text!=hint)tray.Text=hint;
        bool charge=d!=null&&!engine.Paused&&d.IsCharging(DateTime.UtcNow,O);
        int size=Math.Max(16,GetSystemMetrics(49));
        string key=number+charge+size+":"+O.Low;
        if(key==lastIcon)return;
        lastIcon=key;
        using(var b=new Bitmap(size,size))
        using(var g=Graphics.FromImage(b)){
            g.Clear(!live?Color.Silver:d.Last.Percent<=O.Low?Color.Salmon:d.Last.Percent<=Math.Max(20,O.Low)?Color.Gold:Color.FromArgb(197,173,255));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(var f=new Font("Segoe UI",size*(number.Length==3?.53f:.78f),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(number,f,Brushes.Black,new RectangleF(-2,charge?-1:0,size+4,size),fmt);
            if(charge)g.FillPolygon(Brushes.DarkBlue,new[]{new Point(size-3,0),new Point(size-6,5),new Point(size-3,5),new Point(size-5,9),new Point(size,3),new Point(size-3,3)});
            IntPtr h=b.GetHicon();
            try{var old=tray.Icon;tray.Icon=(Icon)Icon.FromHandle(h).Clone();if(old!=null)old.Dispose();}
            finally{DestroyIcon(h);}
        }
    }
    void Notify(string name,int percent,bool critical){
        tray.ShowBalloonTip(6000,name+" · "+percent+"%",L("Conecte o carregador","Connect the charger"),critical?ToolTipIcon.Error:ToolTipIcon.Warning);
        if(O.Sound)System.Media.SystemSounds.Exclamation.Play();
    }
    DateTime bleDue;
    bool scanningBle;
    async void ScanBle(){
        scanningBle=true;
        try{engine.Bluetooth=await System.Threading.Tasks.Task.Run(()=>Providers.Services());}
        catch{engine.Bluetooth.Clear();Log("BLE unavailable");}
        finally{scanningBle=false;bleDue=DateTime.UtcNow.AddSeconds(60);}
    }
    void Pulse(){
        if(O.Bluetooth&&!engine.Paused&&!scanningBle&&DateTime.UtcNow>=bleDue)ScanBle();
        if(DateTime.UtcNow>=rescan){rescan=DateTime.MaxValue;engine.Refresh(true);}
        engine.Tick();PaintTray();if(Visible)Render();
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==537&&(m.WParam.ToInt32()==7||m.WParam.ToInt32()==32768||m.WParam.ToInt32()==32772))
            rescan=DateTime.UtcNow.AddMilliseconds(600);
        base.WndProc(ref m);
    }
    void Wake(object sender,EventArgs e){if(!quitting&&IsHandleCreated)BeginInvoke((Action)(()=>rescan=DateTime.UtcNow));}
    void Quit(){
        quitting=true;ticker.Stop();engine.Stop.Cancel();Log("exit");
        SystemEvents.PowerModeChanged-=Wake;SystemEvents.SessionSwitch-=Wake;
        hints.Dispose();tray.Visible=false;var icon=tray.Icon;tray.Dispose();if(icon!=null)icon.Dispose();
        Application.ExitThread();
    }
    Tray(){
        Directory.CreateDirectory(Root);engine.Transport=new Providers();engine.Opt=Options.Read(Settings);engine.Log=Log;
        ShowInTaskbar=false;Text=Title;
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Setup();
        var h=Handle;
        Draggable(this);
        engine.Changed=(d,n)=>{if(n>0)Notify(NameOf(d),d.Last.Percent,n==2);PaintTray();if(Visible)Render();};
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left){if(Visible)Hide();else OpenPanel();}};
        PaintTray();tray.Visible=true;
        SystemEvents.PowerModeChanged+=Wake;SystemEvents.SessionSwitch+=Wake;
        ticker.Tick+=(s,e)=>Pulse();ticker.Start();
        Log("start 0.3.0");Shown+=(s,e)=>Log("panel open");VisibleChanged+=(s,e)=>Log("visible="+Visible);
    }
    [STAThread] static void Main(string[] args){
        bool first;
        using(var mutex=new Mutex(true,"PeripheralBatteryTray",out first)){
            if(!first)return;
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var app=new Tray()){
                app.Pulse();
                if(args.Contains("--panel"))app.OpenPanel();
                if(args.Contains("--test-critical"))app.Notify(app.L("SIMULAÇÃO","SIMULATION"),5,true);
                Application.Run();
                if(!app.quitting)app.Quit();
            }
        }
    }
}
