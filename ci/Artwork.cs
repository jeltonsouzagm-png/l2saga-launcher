// Original artwork for the open edition. No imported images, game assets or font files.
// Compiled at build time with the Windows .NET Framework compiler.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class Artwork
{
    static Color Hex(string color) { return ColorTranslator.FromHtml("#" + color); }
    static PointF Pt(double x, double y) { return new PointF((float)x, (float)y); }
    static void Shape(Graphics g, Color color, params PointF[] pts)
    {
        using(var fill = new SolidBrush(color)) g.FillPolygon(fill, pts);
    }

    static void Castle(Graphics g, float x, float y, float scale, Color shade, Color light)
    {
        var transform = g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(scale,scale);
        using (var block = new SolidBrush(shade))
        using (var glass = new SolidBrush(light))
        {
            g.FillRectangle(block,-103,-58,206,64);
            for (int i=-103;i<99;i+=10) g.FillRectangle(block,i,-65,5,8);
            for (int i=0;i<5;i++)
            {
                int cx=new int[] {-100, -51, 0, 52, 98}[i];
                int w=new int[] {24,30,44,26,22}[i];
                int h=new int[] {89,124,168,113,82}[i];
                g.FillRectangle(block,cx-w/2,-h,w,h+5);
                g.FillRectangle(block,cx-w/2-3,-h-6,w+6,13);
                int tip=-h-5-w*2;
                Shape(g,shade,Pt(cx-w*.75,-h-4),Pt(cx,tip),Pt(cx+w*.75,-h-4));
                g.FillRectangle(block,cx-1,tip-21,2,27);
                Shape(g,light,Pt(cx+1,tip-20),Pt(cx+19,tip-16),Pt(cx+1,tip-12));
                for(int j=-1;j<=1;j++) g.FillRectangle(glass,cx+j*w/4-1,-h+18,2,9);
            }
        }
        g.Restore(transform);
    }

    static void Scene(string filename, bool dusk)
    {
        int w=1600,h=800;
        using(var bmp=new Bitmap(w,h,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(bmp))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var top=Hex(dusk?"14172E":"152C3D");
            var sun=Hex(dusk?"F1D59B":"FFDFAC");
            var glow=Hex(dusk?"BE847E":"ECB678");
            var dark=Hex(dusk?"171728":"0D2226");
            var sky=new Rectangle(0,0,w,500);
            using(var brush=new LinearGradientBrush(sky,top,glow,90f)) g.FillRectangle(brush,sky);
            var rng=new Random(dusk?287:162);
            int moonX=dusk?883:1130, moonY=dusk?205:250;
            for (int i=0;i<245;i++)
            {
                int x=rng.Next(w),y=rng.Next(340),s=rng.Next(1,4);
                using(var star=new SolidBrush(Color.FromArgb(rng.Next(45,193),sun))) g.FillEllipse(star,x,y,s,s);
            }
            for(int i=0;i<27;i++)
            {
                int r=275-i*7;
                using(var halo=new SolidBrush(Color.FromArgb(5,sun)))g.FillEllipse(halo,moonX-r,moonY-r,r*2,r*2);
            }
            using(var orb=new SolidBrush(sun))g.FillEllipse(orb,moonX-75,moonY-75,150,150);
            using(var ring=new Pen(Color.FromArgb(120,sun),2))g.DrawEllipse(ring,moonX-95,moonY-95,190,190);
            for(int i=0;i<3;i++)
            {
                var points=new List<PointF>();
                points.Add(Pt(0,515));
                for(int j=0;j<=80;j++)
                {
                    double t=j/80.0;
                    double v=334+55*i+Math.Sin(t*20+i)*28+Math.Sin(56*t)*12+rng.Next(-17,17)-Math.Abs(t-.63)*185;
                    points.Add(Pt(w*t,v));
                }
                points.Add(Pt(w,515));
                Shape(g,Color.FromArgb(98+i*42,dark),points.ToArray());
            }
            Castle(g, dusk?567:1240,450,dusk?.96f:1.07f,dark,sun);
            Castle(g, dusk?1280:575,459,.43f,dark,sun);
            // Amber light passes across a narrow lake between wooded banks.
            using(var water=new LinearGradientBrush(new Rectangle(0,493,w,307),
                Hex(dusk?"836777":"737570"),dark,90f)) g.FillRectangle(water,0,493,w,307);
            int reflection=dusk?870:1020;
            for(int i=0;i<46;i++) {
                int radius=380-i*8;
                using(var beam=new SolidBrush(Color.FromArgb(7,glow)))
                    g.FillEllipse(beam,reflection-radius,220,2*radius,548);
            }
            for(int i=0;i<1350;i++) {
                int y=rng.Next(496,798),x=rng.Next(455,1350),span=rng.Next(4,30);
                int brightness=(int)(165*Math.Exp(-Math.Abs(x-reflection)/68.0));
                using(var pen=new Pen(Color.FromArgb(rng.Next(15,58)+brightness,i%4==0?dark:sun),rng.Next(1,4)))
                    g.DrawLine(pen,x-span,y,x+span,y);
            }
            for(int side=0;side<2;side++)
            {
                int edge=side==0?0:w,dir=side==0?1:-1;
                var ridge=new List<PointF>();
                int reach=side==0?891:512;
                ridge.Add(Pt(edge,800));
                for(int j=0;j<=45;j++) {
                    double f=j/45.0;
                    ridge.Add(Pt(edge+dir*reach*f,(side==0?255:297)+(side==0?232:190)*f+Math.Sin(f*14)*9+rng.Next(-6,6)));
                }
                ridge.Add(Pt(edge+dir*(reach+48),499));
                ridge.Add(Pt(edge+dir*(reach-141),511));
                ridge.Add(Pt(edge+dir*(reach-112),525));
                ridge.Add(Pt(edge+dir*(reach-240),532));
                ridge.Add(Pt(edge+dir*(reach-246),800));
                Shape(g,dark,ridge.ToArray());
                for(int j=0;j<133;j++)
                {
                    int k=rng.Next(side==0?725:414),x=edge+dir*k,y=485+k/6+rng.Next(130);
                    double size=(side==0?737-k:426-k)*.49+rng.Next(20,164);
                    var tree=Color.FromArgb(245,Hex(dusk?"101020":"0B191E"));
                    for(int tier=0;tier<6;tier++)
                    {
                        double r=size*(.04+.021*tier),a=y-size+tier*size*.132;
                        Shape(g,tree,Pt(x-r,a+size*.34),Pt(x,a),Pt(x+r,a+size*.34));
                    }
                }
            }
            Shape(g,dark,Pt(0,520),Pt(620,542),Pt(775,576),Pt(797,590),Pt(733,596),Pt(855,607),
                Pt(860,618),Pt(682,630),Pt(765,661),Pt(878,678),Pt(1005,744),Pt(w,760),Pt(w,800),Pt(0,h));
            Shape(g,dark,Pt(w,476),Pt(1313,518),Pt(1242,547),Pt(1090,570),Pt(1244,581),Pt(1300,595),
                Pt(1150,637),Pt(976,656),Pt(1145,670),Pt(870,733),Pt(650,795),Pt(w,h));
            bmp.Save(filename,ImageFormat.Png);
        }
    }

    static void Shield(string folder)
    {
        using(var b=new Bitmap(256,256,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(b))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var shield=new[]{Pt(128,8),Pt(237,46),Pt(220,165),Pt(183,215),Pt(128,248),Pt(73,215),Pt(36,165),Pt(19,46)};
            Shape(g,Hex("11141A"),shield);
            using(var line=new Pen(Hex("E4B467"),10))g.DrawPolygon(line,shield);
            Shape(g,Hex("F7DBA4"),Pt(184,61),Pt(95,61),Pt(65,92),Pt(65,114),Pt(157,149),Pt(141,166),Pt(73,166),Pt(94,193),Pt(156,193),Pt(191,155),Pt(191,131),Pt(99,97),Pt(108,87),Pt(170,87));
            b.Save(Path.Combine(folder,"symbol.png"),ImageFormat.Png);
            int[] sizes={16,24,32,48,64,128,256};
            using(var icon=new BinaryWriter(File.Create(Path.Combine(folder,"launcher.ico"))))
            {
                icon.Write((ushort)0);icon.Write((ushort)1);icon.Write((ushort)sizes.Length);
                var images=new List<byte[]>();int offset=6+16*sizes.Length;
                foreach(int n in sizes)
                using(var resized=new Bitmap(b,n,n))
                using(var stream=new MemoryStream())
                {
                    resized.Save(stream,ImageFormat.Png);
                    icon.Write((byte)(n%256));icon.Write((byte)(n%256));icon.Write((ushort)0);
                    icon.Write((ushort)1);icon.Write((ushort)32);
                    icon.Write((int)stream.Length);icon.Write(offset);
                    offset+=(int)stream.Length;images.Add(stream.ToArray());
                }
                foreach(var bytes in images)icon.Write(bytes);
            }
        }
    }

    [STAThread] public static void Main(string[] args)
    {
        string media=args[0], setup=args[1];
        Directory.CreateDirectory(media);Directory.CreateDirectory(setup);
        Scene(Path.Combine(media,"dawn.png"),false);
        Scene(Path.Combine(media,"dusk.png"),true);
        Shield(media);
        using(var scene=Image.FromFile(Path.Combine(media,"dawn.png")))
        using(var panel=new Bitmap(600,1040,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(panel))
        {
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(scene,new Rectangle(0,0,600,1040),new Rectangle(925,0,462,800),GraphicsUnit.Pixel);
            panel.Save(Path.Combine(setup,"installer-hero.bmp"),ImageFormat.Bmp);
        }
        using(var badge=Image.FromFile(Path.Combine(media,"symbol.png")))
        using(var logo=new Bitmap(520,140,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(logo))
        using(var title=new Font("Georgia",45,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var label=new Font("Segoe UI",19,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Hex("F6DBAC")))
        {
            g.Clear(Hex("11120F"));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(badge,0,5,130,130);
            g.DrawString("L2 SAGA CLUB",title,ink,147f,31f);
            g.DrawString("L A U N C H E R",label,ink,151f,90f);
            logo.Save(Path.Combine(setup,"installer-logo.bmp"),ImageFormat.Bmp);
        }
    }
}
