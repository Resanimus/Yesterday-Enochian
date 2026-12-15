using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal sealed class EwElementForm : EwLayoutForm
    {
        internal EwElementForm(Legacy658 state,Rectangle? initial,Action<uint,Rectangle> commit)
            : base(ElementId,state,initial,commit)
        {
            Text="6.58 · 冰火";
            ClientSize=new Size(56,38);
            TransparencyKey=BackColor=KeyColor;
        }

        private int Value(double now)
        {
            lock(model)
            {
                double left=model.Expires-Math.Max(model.Time,now);
                if(model.Element==0 || left<=0) return editing?15:0;
                return Math.Sign(model.Element)*Math.Min(15,(int)Math.Ceiling(left));
            }
        }
        protected override long KeyAppearance(double now) => editing ? -1 : Value(now)+16;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            if(DrawIfHidden(g)) return;
            int value=Value(clock);
            if(value==0) return;
            g.ScaleTransform(Width/56f,Height/38f);
            if(editing) g.Clear(Color.FromArgb(30,29,45));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=new GraphicsPath())
            using(var shadow=new Pen(Color.FromArgb(21,12,18),5){LineJoin=LineJoin.Round})
            using(var rim=new Pen(value>0?Color.FromArgb(206,59,25):Color.FromArgb(24,108,205),2.4f){LineJoin=LineJoin.Round})
            using(var fill=new LinearGradientBrush(new Rectangle(0,4,56,30),Color.White,
                       value>0?Color.FromArgb(255,184,104):Color.FromArgb(121,226,255),90f))
            using(var format=StringFormat.GenericTypographic)
            {
                path.AddString(Math.Abs(value).ToString(),FontFamily.GenericSansSerif,(int)FontStyle.Bold,34,PointF.Empty,format);
                var bounds=path.GetBounds();
                g.TranslateTransform(28-bounds.Left-bounds.Width/2,19-bounds.Top-bounds.Height/2);
                g.DrawPath(shadow,path);
                g.DrawPath(rim,path);
                g.FillPath(fill,path);
            }
            if(editing)
            {
                g.ResetTransform();
                using(var pen=new Pen(Color.Aquamarine,2)) g.DrawRectangle(pen,1,1,Width-2,Height-2);
            }
        }
    }
}
