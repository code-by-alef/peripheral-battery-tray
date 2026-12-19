using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Collections.Generic;

partial class Tray {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run", RunName="PeripheralBatteryTray";
    static string Command {get{return "\""+Application.ExecutablePath+"\"";}}
    static bool Startup(){
        using(var key=Registry.CurrentUser.OpenSubKey(RunKey))return key!=null&&Command.Equals(key.GetValue(RunName));
    }
    static void Startup(bool on){
        using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
            if(on)key.SetValue(RunName,Command);
            else if(Command.Equals(key.GetValue(RunName)))key.DeleteValue(RunName,false);
        }
    }
    Color bg,card,ink,secondary,accent;
    FlowLayoutPanel cards;
    Label status;
    Button pause;
    string layout;
    readonly Dictionary<Device,Label[]> labels=new Dictionary<Device,Label[]>();
    Label TextAt(Control c,string title,int x,int y,int w,int h,float size,bool bold=false){
        var l=new Label{Text=title,Left=x,Top=y,Width=w,Height=h,ForeColor=bold?ink:secondary,
            Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
        c.Controls.Add(l);return l;
    }
    Button ActionAt(Control c,string text,int x,int y,int width,Action run,bool primary=false){
        var b=new Button{Text=text,Left=x,Top=y,Height=36,Width=width,BackColor=primary?accent:card,ForeColor=primary?bg:ink,
            FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel)};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{run();}catch(Exception ex){MessageBox.Show(ex.Message,Title);}};
        c.Controls.Add(b);return b;
    }
    void Toggle(){engine.Pause(!engine.Paused);Pulse();}
    void UpdateNow(){engine.Refresh();Pulse();}
    void Setup(){
        bool dark=O.Theme==2||O.Theme==0&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
        bg=dark?Color.FromArgb(20,26,33):Color.FromArgb(239,244,247);
        card=dark?Color.FromArgb(33,42,52):Color.White;
        ink=dark?Color.White:Color.FromArgb(21,39,55);
        secondary=dark?Color.LightSteelBlue:Color.FromArgb(65,86,103);
        accent=dark?Color.FromArgb(95,233,192):Color.FromArgb(0,104,90);
        SuspendLayout();
        while(Controls.Count>0)Controls[0].Dispose();
        layout=null;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedToolWindow;StartPosition=FormStartPosition.Manual;
        ClientSize=new Size(398,272);BackColor=bg;KeyPreview=true;
        TextAt(this,L("Baterias","Batteries"),18,9,182,34,23,true);
        status=TextAt(this,"",194,12,186,29,13);status.TextAlign=ContentAlignment.MiddleRight;
        cards=new FlowLayoutPanel{Left=16,Top=55,Width=380,Height=146,AutoScroll=true,WrapContents=false,FlowDirection=FlowDirection.TopDown};
        Controls.Add(cards);
        ActionAt(this,L("Atualizar","Refresh"),16,217,106,UpdateNow,true);
        pause=ActionAt(this,"",130,217,106,Toggle);
        ActionAt(this,L("Preferências","Settings"),244,217,136,Preferences);
        ResumeLayout();
        var menu=new ContextMenuStrip();
        menu.Items.Add(L("Atualizar agora","Refresh now"),null,(s,e)=>UpdateNow());
        var hold=menu.Items.Add("",null,(s,e)=>Toggle());
        menu.Items.Add(L("Configurações","Settings"),null,(s,e)=>Preferences());
        var auto=new ToolStripMenuItem(L("Iniciar com Windows","Start with Windows"));
        auto.Click+=(s,e)=>{try{Startup(!Startup());}catch(Exception ex){MessageBox.Show(ex.Message);}};
        menu.Items.Add(auto);menu.Opening+=(s,e)=>{auto.Checked=Startup();hold.Text=PauseTitle();};
        menu.Items.Add(L("Diagnóstico","Diagnostics"),null,(s,e)=>Diagnostics());
        menu.Items.Add(L("Sobre","About"),null,(s,e)=>MessageBox.Show(Title+" 0.1.0 • MIT\ncode-by-alef\nYJX • Ryan Silva / AreYouLowBattery\nhttps://github.com/code-by-alef/peripheral-battery-tray",Title));
        menu.Items.Add(new ToolStripSeparator());menu.Items.Add(L("Sair","Exit"),null,(s,e)=>Quit());
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;if(old!=null)old.Dispose();
        Render();
    }
    string PauseTitle(){return engine.Paused?L("Retomar","Resume"):L("Pausar","Pause");}
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(e.CloseReason==CloseReason.UserClosing&&!quitting){e.Cancel=true;Hide();}base.OnFormClosing(e);
    }
    protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Escape){Hide();return true;}return base.ProcessCmdKey(ref m,k);}
    void OpenPanel(){
        Render();var a=Screen.FromPoint(Cursor.Position).WorkingArea;
        Location=new Point(a.Right-Width-12,a.Bottom-Height-12);Show();Activate();
    }
    void Render(){
        var devices=engine.All.Values.Where(d=>d.Present||!d.Port.Usb).OrderByDescending(d=>d==Primary()).ThenBy(d=>d.Port.Id).ToList();
        string key=string.Join(",",devices.Select(d=>d.Port.Id));
        if(layout!=key){
            layout=key;labels.Clear();
            while(cards.Controls.Count>0)cards.Controls[0].Dispose();
            int extra=Math.Min(2,Math.Max(0,devices.Count-1))*144;
            ClientSize=new Size(398,272+extra);cards.Height=146+extra;
            foreach(Button b in Controls.OfType<Button>())b.Top=217+extra;
            if(Visible){var area=Screen.FromControl(this).WorkingArea;Top=Math.Min(Top,area.Bottom-Height-12);}
            if(devices.Count==0)TextAt(cards,L("Nenhum dispositivo compatível.\nConecte o receptor YJX e confira o diagnóstico.","No supported device found.\nConnect a YJX receiver and check diagnostics."),0,0,350,115,15);
            foreach(var d in devices){
                var p=new Panel{Width=362,Height=135,BackColor=card,Margin=new Padding(0,0,0,9)};
                cards.Controls.Add(p);
                var name=TextAt(p,NameOf(d),16,9,228,28,18,true);
                var level=TextAt(p,"",241,3,105,52,32,true);level.TextAlign=ContentAlignment.MiddleRight;
                var kind=TextAt(p,d.Port.Ble?"Bluetooth LE":"Mouse  /  HID",16,36,205,21,13);
                var line=new Panel{Left=16,Top=66,Width=330,Height=6,BackColor=bg};p.Controls.Add(line);
                var fill=new Label{BackColor=accent,Height=6};line.Controls.Add(fill);
                labels[d]=new[]{level,fill,TextAt(p,"",16,79,334,24,14,true),TextAt(p,"",16,103,334,23,13),name,kind};
            }
        }
        status.Text=engine.Paused?L("Pausado","Paused"):engine.Problem!=""?engine.Problem:(O.Game?L("Jogo","Game"):L("Automático","Automatic"))+"  ·  "+O.Period+" s";
        pause.Text=PauseTitle();
        foreach(var d in devices){
            var l=labels[d];l[0].Text=Level(d);
            bool live=!engine.Paused&&d.Live(DateTime.UtcNow,O);
            l[0].ForeColor=l[1].BackColor=!live?secondary:d.Last.Percent<=O.Low?Color.IndianRed:accent;
            l[1].Width=Level(d)=="?"?0:(int)(3.3*d.Last.Percent);
            l[2].Text=Detail(d);
            string q=d.Quality(DateTime.UtcNow,O);
            l[3].Text=(live?d.Port.Ble?"GATT":L("Resposta HID","HID reply"):q=="Stale"?L("Desatualizada","Stale"):L("Sem confirmação","Unconfirmed"))+
                (d.Success==default(DateTime)?"":"  "+d.Success.ToLocalTime().ToString("HH:mm:ss"))+
                (!d.Present||d.Blocked||engine.Paused||!d.Port.Supported?"":"   ·   "+L("Próxima ","Next ")+(d.Busy?"…":d.Next.ToLocalTime().ToString("HH:mm:ss")));
        }
    }
    Form Dialog(string title,int height){
        return new Form{Text=title,BackColor=bg,ForeColor=ink,ClientSize=new Size(406,height),StartPosition=FormStartPosition.CenterScreen,
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10)};
    }
    ComboBox Choice(Form f,string title,int y,string[] values,int selected){
        TextAt(f,title,16,y,153,30,14,true);
        var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Left=174,Top=y,Width=214};
        box.Items.AddRange(values);box.SelectedIndex=Math.Max(0,selected);f.Controls.Add(box);return box;
    }
    CheckBox Check(Form f,string title,int y,bool value){
        var b=new CheckBox{Left=18,Top=y,Width=370,Height=28,Text=title,Checked=value};f.Controls.Add(b);return b;
    }
    void Preferences(){
        using(var f=Dialog(L("Preferências","Settings"),535)){
            int[] times={15,30,60,120};
            var interval=Choice(f,L("Intervalo","Interval"),16,times.Select(i=>i+" s").ToArray(),Array.IndexOf(times,O.Seconds));
            var lang=Choice(f,L("Idioma","Language"),55,new[]{"Português (Brasil)","English"},O.English?1:0);
            var theme=Choice(f,L("Tema","Theme"),94,new[]{L("Sistema","System"),L("Claro","Light"),L("Escuro","Dark")},O.Theme);
            var ids=new[]{""}.Concat(engine.All.Keys).ToList();
            var main=Choice(f,L("Principal","Primary"),133,ids.Select(i=>i==""?L("Automático","Automatic"):NameOf(engine.All[i])+" "+(engine.All[i].Port.Ble?"BLE":engine.All[i].Port.Usb?"USB":"RF")).ToArray(),ids.IndexOf(O.Primary));
            TextAt(f,L("Apelido","Nickname"),16,172,150,30,14,true);
            var alias=new TextBox{Left=174,Top=172,Width=214,MaxLength=25};f.Controls.Add(alias);
            Action load=()=>{string s;alias.Enabled=main.SelectedIndex>0;alias.Text=O.Names.TryGetValue(ids[main.SelectedIndex],out s)?s:"";};
            main.SelectedIndexChanged+=(s,e)=>load();load();
            TextAt(f,L("Baixa / crítica (%)","Low / critical (%)"),16,211,155,30,14,true);
            var low=new NumericUpDown{Minimum=2,Maximum=95,Value=O.Low,Left=174,Top=211,Width=96};
            var crit=new NumericUpDown{Minimum=1,Maximum=94,Value=O.Critical,Left=292,Top=211,Width=96};
            f.Controls.Add(low);f.Controls.Add(crit);
            var game=Check(f,L("Jogo • 120 s, pode atrasar alertas","Game • 120 s, alerts may be delayed"),254,O.Game);
            var sound=Check(f,L("Som adicional","Additional sound"),286,O.Sound);
            var auto=Check(f,L("Iniciar com Windows","Start with Windows"),318,Startup());
            ActionAt(f,L("Testar notificações","Test notifications"),16,360,180,Simulate);
            ActionAt(f,L("Diagnóstico","Diagnostics"),208,360,180,Diagnostics);
            var ble=Check(f,L("Bluetooth LE • experimental","Bluetooth LE • experimental"),409,O.Bluetooth);
            ActionAt(f,L("Salvar","Save"),16,473,372,()=>{
                if(crit.Value>=low.Value){MessageBox.Show(L("O crítico deve ser menor que o baixo.","Critical must be lower than low."));return;}
                Startup(auto.Checked);O.Bluetooth=ble.Checked;bleDue=DateTime.MinValue;O.Game=game.Checked;O.Sound=sound.Checked;O.Low=(int)low.Value;O.Critical=(int)crit.Value;
                O.Seconds=times[interval.SelectedIndex];O.Theme=theme.SelectedIndex;O.English=lang.SelectedIndex==1;
                O.Primary=ids[main.SelectedIndex];
                if(O.Primary!=""){if(alias.Text.Trim()=="")O.Names.Remove(O.Primary);else O.Names[O.Primary]=alias.Text.Trim();}
                O.Save(Settings);f.DialogResult=DialogResult.OK;
            },true);
            if(f.ShowDialog()==DialogResult.OK){Setup();UpdateNow();}
        }
    }
    async void Simulate(){
        var title=L("SIMULAÇÃO","SIMULATION");Notify(title,10,false);
        await System.Threading.Tasks.Task.Delay(18000);if(!quitting)Notify(title,5,true);
    }
    void Diagnostics(){
        using(var f=Dialog(L("Diagnóstico","Diagnostics"),424)){
            var view=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Left=16,Top=16,Width=375,Height=330};
            f.Controls.Add(view);
            view.Text=engine.Problem+string.Join("\r\n",engine.All.Values.Select(d=>string.Format("{0} {1:X4}:{2:X2} {3}/{4} {5} {6}",NameOf(d)+(d.Port.Ble?" GATT":" MI_02"),d.Port.Page,d.Port.Usage,d.Port.Input,d.Port.Output,d.Quality(DateTime.UtcNow,O),d.Error)))+
                "\r\n"+(File.Exists(LogFile)?string.Join("\r\n",File.ReadLines(LogFile).Reverse().Take(40)):"");
            ActionAt(f,L("Exportar log","Export log"),16,366,178,()=>{
                using(var save=new SaveFileDialog{FileName="battery.log",Filter="Log|*.log"})if(save.ShowDialog()==DialogResult.OK)File.Copy(LogFile,save.FileName,true);
            },true);
            ActionAt(f,L("Limpar logs","Clear logs"),208,366,182,()=>{
                if(MessageBox.Show(L("Apagar logs locais?","Delete local logs?"),Title,MessageBoxButtons.YesNo)==DialogResult.Yes){File.Delete(LogFile);File.Delete(LogFile+".old");view.Clear();}
            });f.ShowDialog();
        }
    }
}
