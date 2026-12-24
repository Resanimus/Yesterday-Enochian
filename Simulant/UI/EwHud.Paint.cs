using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using Simulant.Core;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Runtime.PlayerActions.Jobs;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed partial class EwHudPiece
    {
        // The native GDI+ arc stroker can return OutOfMemory at subpixel sweep
        // angles. Cache clockwise polygon fans instead, including both endpoints.
        private const int Steps=160;
        private static readonly PointF[][] Fans=MakeFans();
        private static PointF[][] MakeFans()
        {
            var result=new PointF[Steps+1][];
            for (int n=1;n<=Steps;n++)
            {
                var v=result[n]=new PointF[n+2];
                v[0]=new PointF(25,25);
                for(int j=0;j<=n;j++)
                {
                    double angle=j*(Math.PI*2/Steps);
                    v[j+1]=new PointF(25+22.3f*(float)Math.Sin(angle),25-22.3f*(float)Math.Cos(angle));
                }
                if (n==Steps) v[n+1]=v[1];
            }
            return result;
        }

        internal static int CooldownFrame(double remaining)
        {
            if (!(remaining>0) || double.IsInfinity(remaining)) return -1;
            return (int)Math.Round((1-Math.Min(remaining,1))*Steps);
        }

        internal static void Cooldown(Graphics g,int n,bool depleted)
        {
            if (n<0) return;
            using(var shade=new SolidBrush(Color.FromArgb(depleted?146:68,8,5,20)))
                g.FillRectangle(shade,0,0,50,50);
            if (n==0) return;
            var v=Fans[n];
            using(var shine=new LinearGradientBrush(new Rectangle(0,1,50,48),
                Color.FromArgb(137,255,246,255),Color.FromArgb(40,204,202,237),90f))
                g.FillPolygon(shine,v);
            using(var glow=new Pen(Color.FromArgb(86,232,231,255),3.1f))
            using(var white=new Pen(Color.FromArgb(230,255,254,255),1.12f))
            {
                glow.LineJoin=white.LineJoin=LineJoin.Bevel;
                if(n<Steps)
                {
                    g.DrawPolygon(glow,v);
                    g.DrawPolygon(white,v);
                }
                else
                {
                    // No radial seam on the last full frame.
                    g.DrawEllipse(glow,2.7f,2.7f,44.6f,44.6f);
                    g.DrawEllipse(white,2.7f,2.7f,44.6f,44.6f);
                }
            }
        }

        internal static void Label(Graphics g,string text,Font font,Color color,float x,float y,bool right=false)
        {
            if (string.IsNullOrEmpty(text)) return;
            using(var style=StringFormat.GenericTypographic)
            using(var ink=new SolidBrush(color))
            using(var shade=new SolidBrush(Color.FromArgb(205,10,5,20)))
            {
                if (right) x-=g.MeasureString(text,font,500,style).Width;
                g.DrawString(text,font,shade,x-1,y,style);
                g.DrawString(text,font,shade,x+1,y,style);
                g.DrawString(text,font,shade,x,y-1,style);
                g.DrawString(text,font,shade,x,y+1,style);
                g.DrawString(text,font,ink,x,y,style);
            }
        }

        // Five dashes per edge. The top edge moves left, the left edge down.
        internal static float ProcOffset(double seconds) => (float)((seconds*4.74%1)*9.6);
        internal static void Frame(Graphics g,bool lit,bool proc,double clock)
        {
            using(var rim=new LinearGradientBrush(new Rectangle(0,0,50,50),
                lit?Color.FromArgb(255,255,214):Color.FromArgb(202,191,180),
                lit?Color.FromArgb(255,153,35):Color.FromArgb(84,70,68),90f))
            using(var pen=new Pen(rim,lit?1.9f:1f))
            {
                g.DrawRectangle(Pens.Black,0,0,49,49);
                g.DrawRectangle(pen,1,1,47,47);
                using(var edge=new Pen(Color.FromArgb(115,255,255,255)))
                    g.DrawLine(edge,2,2,47,2);
            }
            if(!proc) return;
            float phase=ProcOffset(clock);
            using(var amber=new Pen(Color.FromArgb(235,255,145,18),4.1f))
            using(var white=new Pen(Color.FromArgb(255,255,244,146),2.35f))
            using(var dark=new Pen(Color.FromArgb(230,25,13,35),3.8f))
            {
                for(int k=0;k<4;k++)
                {
                    var restore=g.Save();
                    g.TranslateTransform(25,25);
                    g.RotateTransform(k*90);
                    g.DrawLine(dark,-24,-24,24,-24);
                    for(int j=0;j<=5;j++)
                    {
                        float x=-24+j*9.6f-phase;
                        float a=Math.Max(-24,x),b=Math.Min(24,x+5);
                        if(b-a<.05f) continue;
                        g.DrawLine(amber,a,-24,b,-24);
                        g.DrawLine(white,a,-24,b,-24);
                    }
                    g.Restore(restore);
                }
            }
        }

        private void DrawIcon(Graphics g,Bitmap image,string name,bool dim,int sweep,bool lit,bool proc)
        {
            if (image!=null) g.DrawImage(image,0,0,SizePx,SizePx);
            else
            {
                using(var bg=new LinearGradientBrush(new Rectangle(0,0,50,50),Color.FromArgb(91,54,148),Color.FromArgb(23,16,52),65))
                    g.FillRectangle(bg,0,0,50,50);
                Label(g,name,normal,Gold,11,14);
            }
            if (dim && sweep<0)
                using(var shade=new SolidBrush(Color.FromArgb(155,4,4,17))) g.FillRectangle(shade,0,0,50,50);
            Cooldown(g,sweep,dim);
            if (!bar)
            {
                using(var shadow=new LinearGradientBrush(new Rectangle(0,26,50,24),
                    Color.Transparent,Color.FromArgb(135,6,4,15),90f))
                    g.FillRectangle(shadow,0,26,50,24);
                using(var gloss=new LinearGradientBrush(new Rectangle(0,0,50,10),
                    Color.FromArgb(56,255,254,244),Color.Transparent,90f))
                    g.FillRectangle(gloss,0,0,50,10);
            }
            Frame(g,lit,proc,clock);
        }

        // Wide, hairline numerals at a fixed advance keep the timer stationary
        // even when the seconds value rolls over. One path per digit per cast HUD.
        private GraphicsPath[] digits;
        private static GraphicsPath[] MakeDigits()
        {
            var result=new GraphicsPath[10];
            for(int i=0;i<result.Length;i++) result[i]=new GraphicsPath();
            var zero=result[0];
            zero.AddLine(4,0,13,0);
            zero.AddBezier(13,0,16,0,17,1,17,4);
            zero.AddLine(17,4,17,11);
            zero.AddBezier(17,11,17,14,16,15,13,15);
            zero.AddLine(13,15,4,15);
            zero.AddBezier(4,15,1,15,0,14,0,11);
            zero.AddLine(0,11,0,4);
            zero.AddBezier(0,4,0,1,1,0,4,0);
            zero.CloseFigure();
            result[1].AddLines(new PointF[]{new PointF(5,4),new PointF(11,0),new PointF(11,15)});
            var two=result[2];
            two.AddBezier(0,4,0,1,1,0,5,0);
            two.AddLine(5,0,12,0);
            two.AddBezier(12,0,16,0,17,1,17,4);
            two.AddBezier(17,4,17,7,16,7,12,8);
            two.AddLine(12,8,4,9);
            two.AddBezier(4,9,1,9,0,10,0,13);
            two.AddLine(0,13,0,15);
            two.AddLine(0,15,17,15);
            for(int n=3;n<=9;n++)
            {
                var p=result[n];
                if(n==7)
                {
                    p.AddLines(new PointF[]{new PointF(0,0),new PointF(17,0),new PointF(6,15)});
                    continue;
                }
                if(n==4)
                {
                    p.AddLines(new PointF[]{new PointF(17,11),new PointF(0,11),new PointF(12,0),new PointF(13,0),new PointF(13,15)});
                    continue;
                }
                if(n==5) { p.AddLine(17,0,0,0); p.AddLine(0,0,0,7.5f); }
                else
                {
                    if(n==6 || n==8 || n==9) p.AddBezier(0,n==6?11:4,0,1,0,0,5,0);
                    else p.AddBezier(0,3,0,1,1,0,5,0);
                    p.AddLine(5,0,12,0);
                    if(n!=6) p.AddBezier(12,0,19,0,19,7.5f,12,7.5f);
                    else p.AddBezier(12,0,16,0,17,1,17,3);
                }
                p.StartFigure();
                p.AddLine(n==3?5:n==5?0:3,7.5f,12,7.5f);
                if(n==9) { p.StartFigure(); p.AddBezier(17,11,17,14,16,15,12,15); }
                else p.AddBezier(12,7.5f,19,7.5f,19,15,12,15);
                p.AddLine(12,15,5,15);
                if(n==6 || n==8) p.AddBezier(5,15,-1,15,-1,7.5f,4,7.5f);
                else p.AddBezier(5,15,1,15,0,14,0,12);
                if(n==8 || n==9)
                {
                    p.StartFigure();
                    p.AddBezier(0,4,0,7,1,7.5f,4,7.5f);
                }
                if(n==9)
                {
                    p.StartFigure();
                    p.AddLine(17,4,17,11);
                }
            }
            return result;
        }

        private void DrawTimer(Graphics g,double left)
        {
            if(digits==null) digits=MakeDigits();
            string text=left.ToString("00.00",CultureInfo.InvariantCulture);
            var old=g.Save();
            g.TranslateTransform(150,33);
            using(var shade=new Pen(Color.FromArgb(150,119,82,50),3.6f))
            using(var ink=new Pen(Color.FromArgb(255,247,221),1.75f))
            {
                ink.LineJoin=shade.LineJoin=LineJoin.Round;
                foreach(char c in text)
                {
                    if(c=='.')
                    {
                        g.FillRectangle(Brushes.Cornsilk,0,13,2.6f,2.6f);
                        g.TranslateTransform(6,0);
                        continue;
                    }
                    var path=digits[c-'0'];
                    g.DrawPath(shade,path);
                    g.DrawPath(ink,path);
                    g.TranslateTransform(21,0);
                }
            }
            g.Restore(old);
        }

        private void DrawBar(Graphics g,uint spell,double cast,double left)
        {
            if(editing) { spell=25797;cast=2.42;left=1.06; }
            if (!CastVisible(spell,cast,left)) return;
            string name=(spell==25880?"催眠":((BlackMageActions.ActionId)spell).ToString());
            var face=spell==25797?icon:spells.TryGetValue(spell,out var other)?other:null;
            DrawIcon(g,face,name,false,-1,false,false);
            // Cover the original name and numbers too: the client can be displaying
            // a different action for the same input.
            using(var bg=new LinearGradientBrush(new Rectangle(50,0,194,50),
                Color.FromArgb(34,31,37),Color.FromArgb(17,16,23),90f))
                g.FillRectangle(bg,50,0,194,50);
            Label(g,name,normal,Gold,56,-1);
            Label(g,editing?"左拖移动   右拖缩放":"发动中",normal,editing?Mint:Gold,56,30);
            if (!editing) DrawTimer(g,left);
            g.FillRectangle(Brushes.Black,56,18,185,13);
            using(var track=new LinearGradientBrush(new Rectangle(57,19,183,11),
                Color.FromArgb(29,28,34),Color.FromArgb(76,72,78),90f))
                g.FillRectangle(track,57,19,183,11);
            var width=(float)(183*Math.Min(1,Math.Max(0,1-left/cast)));
            if(width>=.5f)
            {
                using(var fill=new LinearGradientBrush(new Rectangle(57,19,183,11),
                    Color.FromArgb(176,48,98),Color.FromArgb(255,130,190),0f))
                    g.FillRectangle(fill,57,19,width,11);
                using(var glass=new LinearGradientBrush(new Rectangle(57,19,183,11),
                    Color.FromArgb(100,255,229,240),Color.FromArgb(34,70,5,24),90f))
                    g.FillRectangle(glass,57,19,width,11);
                g.DrawLine(Pens.MistyRose,56+width,19,56+width,29);
            }
            EwSlideFrame.Draw(g,57,19,183,11,cast,left);
        }

        private bool paintReported;
        protected override void WndProc(ref Message m)
        {
            if(FloatingSharp && m.Msg==0x21){m.Result=(IntPtr)3;return;}
            base.WndProc(ref m);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(!FloatingSharp || editing){base.OnMouseDown(e);return;}
            var trial=model.Virtual;
            if(e.Button==MouseButtons.Left && Visible && trial.Active && !trial.Editing &&
                e.Y>=Height*6/63 && e.Y<Height*56/63)
                trial.Submit?.Invoke(3574,"floating",0);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(FloatingSharp)Cursor=editing?Cursors.SizeAll:Cursors.Hand;
            base.OnMouseMove(e);
        }
        protected override long KeyAppearance(double now)
        {
            if (bar || editing || dragging) return -1;
            lock(model)
            {
                now=Math.Max(now,model.Time);
                if(Legacy658.IsThunder(id))
                {
                    if(model.ThunderEnd>now) return -1;
                    int f=CooldownFrame(model.GcdLength>0?(model.GcdEnd-now)/model.GcdLength:0);
                    return 2+f+(model.Mp<400?256:0);
                }
                double remaining=Math.Max(0,model.NextCharge-(now-model.Time));
                return 2+CooldownFrame(remaining/30)+256L*(long)Math.Ceiling(remaining)
                    +8192L*model.Charges+(model.SharpEnd>now?32768:0)
                    +(FloatingSharp ? (long)Math.Ceiling(Math.Max(0,model.SharpEnd-now))*65536L : 0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            if (DrawIfHidden(g)) return;
            if (Width<=0 || Height<=0) return;
            try
            {
                g.ScaleTransform(Width/(float)(bar?BarWidth:SizePx),Height/(float)(bar?SizePx:63));
                if(!bar) g.TranslateTransform(0,6);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                uint spell;
                int charges,mp,cost;
                double cast,left,gcd,charge,sharp;
                lock(model)
                {
                    double now=Math.Max(model.Time,clock);
                    spell=model.LastSpell;
                    cast=model.CastLength;
                    left=model.CastEnd-now;
                    gcd=model.GcdLength>0?(model.GcdEnd-now)/model.GcdLength:0;
                    mp=model.Mp;
                    cost=model.ThunderEnd>now?0:Legacy658.ThunderBaseCost;
                    charges=model.Charges;
                    charge=Math.Max(0,model.NextCharge-(now-model.Time));
                    sharp=model.SharpEnd-now;
                }
                if (bar) DrawBar(g,spell,cast,left);
                else
                {
                    if(Legacy658.IsThunder(id))
                    {
                        DrawIcon(g,icon,id==153?"暴雷":"霹雷",mp<cost,CooldownFrame(gcd),cost==0,cost==0);
                        // Cover the native 800 MP label below the face.
                        using(var shadow=new SolidBrush(Color.FromArgb(30,20,36))) g.FillRectangle(shadow,0,49,30,7);
                        Label(g,cost.ToString(),number,mp<cost?Color.FromArgb(255,114,111):cost==0?Gold:Violet,0,39);
                    }
                    else
                    {
                        DrawIcon(g,icon,"激情",charges==0,CooldownFrame(charge/30),sharp>0,false);
                        if(FloatingSharp && sharp>0)Label(g,Math.Ceiling(sharp).ToString("0"),normal,Mint,49,0,true);
                        if (charges<2) Label(g,Math.Ceiling(charge).ToString("0"),number,Color.White,1,38);
                        var saveText=g.Save();
                        g.TranslateTransform(49,35);
                        g.ScaleTransform(1.42f,.91f);
                        Label(g,charges.ToString(),large,charges==0?Color.FromArgb(255,66,48):Color.FromArgb(255,191,100),0,0,true);
                        g.Restore(saveText);
                    }
                }
                if(editing)
                {
                    using(var border=new Pen(Mint,3)) g.DrawRectangle(border,1.5f,1.5f,bar?241:47,47);
                    if(!bar)
                    {
                        g.FillRectangle(Brushes.Black,3,15,44,20);
                        Label(g,id==153?"暴雷":id==7420?"霹雷":"激情",normal,Mint,11,15);
                    }
                }
            }
            catch(Exception ex) when(ex is OutOfMemoryException || ex is ExternalException || ex is ArgumentException)
            {
                // WinForms permanently paints a red X if a GDI+ failure escapes WM_PAINT.
                // Retain this frame's base layer, report once and retry on the next tick.
                previousKey=-1;
                if (!paintReported)
                {
                    paintReported=true;
                    EwTrace.Write($"[EW658] HUD paint key={id} {Width}x{Height} {ex.GetType().Name}");
                }
            }
        }
    }
}
