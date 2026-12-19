// Regenerate from repository root: compile this file with Framework csc, then run it.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
class IconArt {
    static GraphicsPath Rounded(int x,int y,int w,int h,int radius){
        var path=new GraphicsPath();
        int d=2*radius;
        path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
        path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
        path.CloseFigure();return path;
    }
    static Bitmap Render(int size){
        var result=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(var source=new Bitmap(size*4,size*4,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(source)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/64f,size/64f);
            var box=new Rectangle(0,0,256,256);
            using(var tile=Rounded(4,4,248,248,59))
            using(var paint=new LinearGradientBrush(box,Color.FromArgb(70,54,113),Color.FromArgb(22,19,36),65))
            using(var edge=new Pen(Color.FromArgb(102,162,132,235),3)){
                g.FillPath(paint,tile);g.DrawPath(edge,tile);
            }
            bool tiny=size<=24;
            using(var mouse=Rounded(tiny?52:57,tiny?24:29,tiny?152:142,tiny?208:198,tiny?76:71))
            using(var body=new LinearGradientBrush(box,Color.FromArgb(231,217,255),Color.FromArgb(152,112,255),71))
            using(var ink=new SolidBrush(Color.FromArgb(42,32,67)))
            using(var wheel=Rounded(tiny?117:119,52,tiny?22:18,39,tiny?11:9)){
                g.FillPath(body,mouse);g.FillPath(ink,wheel);
                g.FillPolygon(ink,new[]{new Point(150,98),new Point(88,159),new Point(121,159),
                    new Point(107,205),new Point(169,137),new Point(136,137)});
            }
            using(var down=Graphics.FromImage(result)){
                down.InterpolationMode=InterpolationMode.HighQualityBicubic;
                down.PixelOffsetMode=PixelOffsetMode.HighQuality;
                down.DrawImage(source,new Rectangle(0,0,size,size));
            }
        }
        return result;
    }
    static byte[] Encode(int n){
        using(var b=Render(n))
        using(var stream=new MemoryStream())
        using(var writer=new BinaryWriter(stream)){
            if(n==256){
                b.Save("assets/icon.png",ImageFormat.Png);
                b.Save(stream,ImageFormat.Png);
            }else{
                writer.Write(40);writer.Write(n);writer.Write(2*n);
                writer.Write((short)1);writer.Write((short)32);
                writer.Write(0);writer.Write(n*n*4);writer.Write(new byte[16]);
                for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)writer.Write(b.GetPixel(x,y).ToArgb());
                int stride=((n+31)/32)*4;
                for(int y=n-1;y>=0;y--){
                    var row=new byte[stride];
                    for(int x=0;x<n;x++)if(b.GetPixel(x,y).A==0)row[x/8]|=(byte)(128>>(x%8));
                    writer.Write(row);
                }
            }
            return stream.ToArray();
        }
    }
    static void Main(){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        var frames=new List<byte[]>();
        using(var w=new BinaryWriter(File.Create("assets/PeripheralBatteryTray.ico"))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(int n in sizes){
                var data=Encode(n);frames.Add(data);
                w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(data.Length);w.Write(offset);offset+=data.Length;
            }
            foreach(var data in frames)w.Write(data);
        }
    }
}
