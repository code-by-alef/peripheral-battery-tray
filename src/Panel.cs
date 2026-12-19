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
    readonly Dictionary<Device,ReadingTile> tiles=new Dictionary<Device,ReadingTile>();
    readonly ToolTip hints=new ToolTip{InitialDelay=280,ReshowDelay=100};
    bool dark;
    Color wash;
    Point drag;
    bool moving;
    void Draggable(Control c){
        c.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){moving=true;drag=PointToClient(Cursor.Position);}};
        c.MouseMove+=(s,e)=>{if(moving&&e.Button==MouseButtons.Left)Location=new Point(Cursor.Position.X-drag.X,Cursor.Position.Y-drag.Y);};
        c.MouseUp+=(s,e)=>moving=false;
    }
    GlyphButton CommandIcon(string name,string glyph,int x,Action run){
        var b=new GlyphButton{Left=x,Top=12,Width=34,Height=34,AccessibleName=name,Cursor=Cursors.Hand,
            Symbol=glyph,ForeColor=secondary,BackColor=bg,Hover=wash,Active=accent,TabStop=true};
        hints.SetToolTip(b,name);b.Click+=(s,e)=>{try{run();}catch(Exception ex){MessageBox.Show(ex.Message,Title);}};
        Controls.Add(b);return b;
    }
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
        dark=O.Theme==2||O.Theme==0&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
        bg=dark?Color.FromArgb(23,21,34):Color.FromArgb(245,243,253);
        card=dark?Color.FromArgb(39,36,55):Color.White;
        ink=dark?Color.FromArgb(248,246,255):Color.FromArgb(36,29,56);
        secondary=dark?Color.FromArgb(187,181,209):Color.FromArgb(90,82,113);
        accent=dark?Color.FromArgb(192,166,255):Color.FromArgb(101,55,189);
        wash=dark?Color.FromArgb(62,51,91):Color.FromArgb(235,228,255);
        SuspendLayout();hints.RemoveAll();
        while(Controls.Count>0)Controls[0].Dispose();
        layout=null;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        ClientSize=new Size(382,230);BackColor=bg;KeyPreview=true;
        Draggable(TextAt(this,L("Baterias","Batteries"),16,10,178,36,21,true));
        CommandIcon(L("Atualizar agora","Refresh now"),"refresh",208,UpdateNow);
        pause=CommandIcon(PauseTitle(),"pause",248,Toggle);
        CommandIcon(L("Preferências","Settings"),"settings",288,Preferences);
        CommandIcon(L("Fechar painel","Hide panel"),"close",332,Hide);
        cards=new FlowLayoutPanel{Left=14,Top=57,Width=368,Height=131,AutoScroll=true,WrapContents=false,FlowDirection=FlowDirection.TopDown};
        Controls.Add(cards);
        status=TextAt(this,"",18,191,346,27,13);
        Draggable(status);
        ResumeLayout();
        var menu=new ContextMenuStrip();
        menu.Items.Add(L("Atualizar agora","Refresh now"),null,(s,e)=>UpdateNow());
        var hold=menu.Items.Add("",null,(s,e)=>Toggle());
        menu.Items.Add(L("Configurações","Settings"),null,(s,e)=>Preferences());
        var auto=new ToolStripMenuItem(L("Iniciar com Windows","Start with Windows"));
        auto.Click+=(s,e)=>{try{Startup(!Startup());}catch(Exception ex){MessageBox.Show(ex.Message);}};
        menu.Items.Add(auto);menu.Opening+=(s,e)=>{auto.Checked=Startup();hold.Text=PauseTitle();};
        menu.Items.Add(L("Diagnóstico","Diagnostics"),null,(s,e)=>Diagnostics());
        menu.Items.Add(L("Sobre","About"),null,(s,e)=>MessageBox.Show(Title+" 0.3.0 • MIT\ncode-by-alef\nYJX • Ryan Silva / AreYouLowBattery\nhttps://github.com/code-by-alef/peripheral-battery-tray",Title));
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
        var now=DateTime.UtcNow;
        var main=Primary();
        var devices=engine.All.Values.Where(d=>!d.Blocked&&(d.Present||!d.Port.Usb))
            .OrderByDescending(d=>d==main).ThenBy(d=>d.Port.Id).ToList();
        string key=string.Join(",",devices.Select(d=>d.Port.Id));
        if(layout!=key){
            layout=key;tiles.Clear();
            while(cards.Controls.Count>0)cards.Controls[0].Dispose();
            int extra=Math.Min(2,Math.Max(0,devices.Count-1))*131;
            ClientSize=new Size(382,230+extra);cards.Height=131+extra;status.Top=191+extra;
            using(var outline=Shapes.Round(0,0,Width,Height,18)){
                var old=Region;Region=new Region(outline);if(old!=null)old.Dispose();
            }
            if(Visible){var area=Screen.FromControl(this).WorkingArea;Top=Math.Min(Top,area.Bottom-Height-12);}
            if(devices.Count==0)TextAt(cards,L("Nenhum dispositivo compatível.\nConecte o receptor e confira o diagnóstico.","No supported device found.\nConnect the receiver and check diagnostics."),0,0,350,115,15);
            foreach(var d in devices){
                var tile=new ReadingTile(this,d){Width=devices.Count>3?344:354,Height=123,BackColor=bg,Margin=new Padding(0,0,0,8)};
                cards.Controls.Add(tile);tiles[d]=tile;
            }
        }
        status.Text=engine.Paused?L("Monitoramento pausado","Monitoring paused"):engine.Problem!=""?engine.Problem:
            (O.Game?L("Modo jogo","Game mode"):L("Automático","Automatic"))+"  ·  "+O.Period+" s";
        if(!engine.Paused&&main!=null&&main.Present&&main.Port.Supported&&engine.Problem==""){
            int left=Math.Max(0,(int)Math.Ceiling((main.Next-now).TotalSeconds));
            status.Text+="      "+(main.Busy?L("Consultando…","Reading…"):L("Próxima leitura em ","Next read in ")+left+" s");
        }
        if(pause.AccessibleName!=PauseTitle()){
            pause.AccessibleName=PauseTitle();hints.SetToolTip(pause,PauseTitle());
            ((GlyphButton)pause).Symbol=engine.Paused?"play":"pause";pause.Invalidate();
        }
        foreach(var tile in tiles.Values)tile.UpdateReading(now);
    }
    Form Dialog(string title,int height){
        return new Form{Text=title,Icon=Icon,BackColor=bg,ForeColor=ink,ClientSize=new Size(406,height),StartPosition=FormStartPosition.CenterScreen,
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
