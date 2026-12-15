using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal static class EwSlideFrame
    {
        internal static float WindowWidth(float width,double total)
            => total>0 ? width*(float)Math.Min(1,.5/total) : 0;
        internal static bool Green(double left) => left>0 && left<.5;

        internal static void Draw(Graphics g,float x,float y,float width,float height,double total,double left)
        {
            if (!(total>0 && left>0)) return;
            float w=WindowWidth(width,total);
            var edge=Green(left)?Color.FromArgb(65,255,139):Color.FromArgb(255,59,65);
            float start=x+width-w;
            using(var glow=new SolidBrush(Color.FromArgb(34,edge)))
            using(var shadow=new Pen(Color.FromArgb(200,12,9,16),3))
            using(var line=new Pen(edge,2))
            {
                g.FillRectangle(glow,start,y,w,height);
                g.DrawRectangle(shadow,start,y-1,w,height+2);
                g.DrawRectangle(line,start,y-1,w,height+2);
            }
        }
    }

    internal sealed class EwTickForm : EwLayoutForm
    {
        private readonly Font label=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel);
        private readonly Font number=new Font("Consolas",15,FontStyle.Bold,GraphicsUnit.Pixel);

        internal EwTickForm(Legacy658 state,Rectangle? initial,Action<uint,Rectangle> commit)
            : base(TickId,state,Compact(initial),commit)
        {
            Text="6.58 · 跳蓝";
            ClientSize=new Size(208,20);
            BackColor=Color.FromArgb(21,23,37);
            Opacity=.94;
        }

        internal static Rectangle? Compact(Rectangle? saved)
        {
            if (!(saved is Rectangle r) || Math.Abs(r.Height-r.Width*26.0/244)>.51) return saved;
            double s=r.Width/244.0;
            return new Rectangle(r.X+(int)Math.Round(36*s),r.Y+(int)Math.Round(3*s),
                (int)Math.Round(208*s),(int)Math.Round(20*s));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            if (DrawIfHidden(g)) return;
            double period,elapsed;
            bool paused;
            lock(model)
            {
                period=model.TickLength;
                paused=model.TickPaused;
                var remaining=model.TickIn-Math.Max(0,clock-model.Time);
                elapsed=EwClockForm.Elapsed(remaining,period);
            }
            g.ScaleTransform(Width/208f,Height/20f);
            g.TranslateTransform(-36,-3);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.FillRectangle(Brushes.Black,39,7,154,12);
            using(var track=new SolidBrush(Color.FromArgb(53,64,87))) g.FillRectangle(track,40,8,152,10);
            if (!paused && period>0)
            {
                float w=152*(float)Math.Min(1,elapsed/period);
                if(w>=.5f)
                {
                    using(var fill=new LinearGradientBrush(new Rectangle(40,8,152,10),
                        Color.FromArgb(55,127,231),Color.FromArgb(118,236,254),0f))
                        g.FillRectangle(fill,40,8,w,10);
                    g.DrawLine(Pens.LightCyan,39+w,8,39+w,17);
                }
                if(period==3) for(int t=1;t<3;t++)
                    g.DrawLine(Pens.MidnightBlue,40+152*t/3,8,40+152*t/3,17);
            }
            if(paused) g.DrawString("暂停",label,Brushes.Silver,200,4);
            else g.DrawString(elapsed.ToString("0.00"),number,Brushes.LightCyan,198,5);
            if(editing)
                using(var pen=new Pen(Color.Aquamarine,2)) g.DrawRectangle(pen,37,4,206,18);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing){ label.Dispose();number.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
