using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Shapes {
    public static GraphicsPath Round(float x,float y,float w,float h,float radius){
        float d=Math.Min(Math.Min(w,h),radius*2);
        var p=new GraphicsPath();
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
        return p;
    }
    public static void Box(Graphics g,Color c,float x,float y,float w,float h,float r){
        using(var b=new SolidBrush(c))using(var p=Round(x,y,w,h,r))g.FillPath(b,p);
    }
}
sealed class GlyphButton:Button {
    public string Symbol;
    public Color Active,Hover;
    bool over;
    public GlyphButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        bool hot=over||Focused&&ShowFocusCues;
        g.Clear(BackColor);
        if(hot)Shapes.Box(g,Hover,0,0,33,33,10);
        using(var p=new Pen(hot?Active:ForeColor,1.8f)){
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            switch(Symbol){
                case "pause":p.Width=3;g.DrawLine(p,13,10,13,24);g.DrawLine(p,21,10,21,24);break;
                case "play":g.DrawPolygon(p,new[]{new Point(12,9),new Point(24,17),new Point(12,25)});break;
                case "refresh":
                    g.DrawArc(p,9,9,16,16,35,275);
                    g.DrawLines(p,new[]{new Point(23,7),new Point(23,12),new Point(18,12)});break;
                case "settings":
                    for(int j=0;j<3;j++){
                        int y=11+6*j,x=j==1?20:14;
                        g.DrawLine(p,8,y,x-3,y);g.DrawLine(p,x+3,y,26,y);g.DrawEllipse(p,x-2,y-2,4,4);
                    }break;
                case "close":g.DrawLine(p,11,11,23,23);g.DrawLine(p,23,11,11,23);break;
            }
        }
    }
}
partial class Tray {
    sealed class ReadingTile:Control {
        readonly Tray ui;
        readonly Device d;
        readonly Font name=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly Font small=new Font("Segoe UI",13,GraphicsUnit.Pixel);
        readonly Font number=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel);
        string title,level,sub,foot;
        bool charge,current;
        int percent;
        public ReadingTile(Tray owner,Device device){
            ui=owner;d=device;DoubleBuffered=true;
            AccessibleRole=AccessibleRole.StaticText;
        }
        protected override void Dispose(bool disposing){
            if(disposing){name.Dispose();small.Dispose();number.Dispose();}
            base.Dispose(disposing);
        }
        string L(string pt,string en){return ui.L(pt,en);}
        public void UpdateReading(DateTime now){
            bool paused=ui.engine.Paused;
            charge=!paused&&d.IsCharging(now,ui.O);
            current=!paused&&d.Live(now,ui.O);
            Device source=d;
            if(d.Port.Usb&&!current&&!d.Recent(now)){
                var radio=ui.engine.All.Values.Where(r=>r.Blocked&&r.Present&&r.Recent(now)).ToList();
                if(radio.Count==1&&ui.engine.All.Values.Count(x=>x.Present&&x.Port.Usb)==1)source=radio[0];
            }
            percent=source.Recent(now)?source.Last.Percent:-1;
            level=percent<0?"?":percent+"%";
            title=ui.NameOf(d);
            string mode=d.Port.Ble?"Bluetooth LE":d.Port.Usb?"USB-C":"2.4 GHz";
            string state=paused?L("Pausado","Paused"):!d.Present?L("Desconectado","Disconnected"):
                charge?L("Carregando","Charging"):!d.Port.Supported?L("Sem suporte","Unsupported"):
                d.Suspect?L("Nível incerto","Level unknown"):!current?L("Sem resposta","No reply"):
                d.Port.Ble?L("Conectado","Connected"):d.Port.Usb?L("Cabo conectado","Cable connected"):L("Na bateria","On battery");
            sub=mode+"  ·  "+state;
            int age=(int)Math.Max(0,(now-source.Success).TotalSeconds);
            string elapsed=age<60?age+" s":(age/60)+" min";
            if(current)foot=L("Atualizado há ","Updated ")+elapsed+L(""," ago")+"   ·   "+source.Success.ToLocalTime().ToString("HH:mm:ss");
            else if(percent>=0)foot=(source!=d?L("Último RF","Last RF"):L("Último nível","Last level"))+" · "+elapsed+L(" atrás"," ago");
            else foot=L("Nível indisponível","Level unavailable");
            if(d.Suspect&&!paused)foot+=L("  ·  100% não confirmado","  ·  100% unconfirmed");
            else if(!current&&!paused&&percent>=0)foot+=L("  ·  Desatualizado","  ·  Stale");
            string text=title+" "+sub+" "+level+" "+foot;
            if(AccessibleName!=text){AccessibleName=text;Invalidate();}
        }
        static void Write(Graphics g,string s,Font f,Color c,int x,int y,int width,int height,bool right=false){
            TextRenderer.DrawText(g,s,f,new Rectangle(x,y,width,height),c,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|
                TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|(right?TextFormatFlags.Right:TextFormatFlags.Left));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Shapes.Box(g,ui.card,0,0,Width-1,Height-1,14);
            Shapes.Box(g,ui.wash,16,15,44,44,13);
            using(var p=new Pen(ui.accent,1.8f)){
                p.StartCap=p.EndCap=LineCap.Round;
                if(d.Port.Ble){
                    g.DrawLines(p,new[]{new Point(31,30),new Point(45,43),new Point(38,49),new Point(38,25),new Point(45,31),new Point(31,44)});
                }else{
                    using(var mouse=Shapes.Round(29,24,18,26,9))g.DrawPath(p,mouse);
                    g.DrawLine(p,38,29,38,34);
                }
            }
            Color tint=!current?ui.secondary:percent<=ui.O.Low?Color.FromArgb(239,107,117):ui.accent;
            Write(g,title,name,ui.ink,72,12,Width-180,26);
            Write(g,sub,small,ui.secondary,72,37,Width-166,22);
            Write(g,level,number,tint,Width-105,14,88,43,true);
            if(charge){
                int x=Width-94;
                using(var bolt=new SolidBrush(ui.accent))g.FillPolygon(bolt,new[]{new Point(x,25),new Point(x-10,38),new Point(x-3,38),new Point(x-6,47),new Point(x+6,33),new Point(x,33)});
            }
            int length=Width-34;
            Shapes.Box(g,ui.bg,16,73,length,7,4);
            if(percent>0){
                using(var path=Shapes.Round(16,73,length*percent/100f,7,4))
                using(var brush=new LinearGradientBrush(new Rectangle(16,73,length,7),tint,current&&percent>ui.O.Low?(ui.dark?Color.FromArgb(147,132,255):Color.FromArgb(131,78,221)):tint,0f))
                    g.FillPath(brush,path);
            }
            Write(g,foot,small,ui.secondary,16,87,length,26);
        }
    }
}
