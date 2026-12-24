using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal sealed class EwTargetForm : EwLayoutForm
    {
        internal const int RowWidth=120, RowHeight=54;
        // Status rows, not action rows. Only one of the two Thunder effects can be active.
        private static readonly uint[] Effects={7560,153,7420,Virtual658.Sleep};
        private static readonly uint[] StatusIds={1203,163,1210,3};
        private readonly Bitmap[] icons=new Bitmap[4];
        private readonly double[] left=new double[4];
        private readonly FontFamily digits=new FontFamily("Segoe UI");

        private static Rectangle? Upgrade(Rectangle? bounds)
        {
            // R14.4 stored a 252 x 48 panel. Keep the anchor and the user's zoom.
            if(bounds is Rectangle old && old.Width>3*old.Height)
                return new Rectangle(old.X,old.Y,(int)Math.Round(old.Width*RowWidth/252d),
                    (int)Math.Round(old.Width*RowHeight/252d));
            return bounds;
        }

        internal EwTargetForm(Legacy658 state,Rectangle? bounds,Action<uint,Rectangle> commit)
            :base(TargetId,state,Upgrade(bounds),commit)
        {
            Text="6.58 · 目标状态";
            ClientSize=new Size(RowWidth,RowHeight);
            TransparencyKey=BackColor=KeyColor;
            Opacity=.995;
            var data=GameDataService.Instance;
            if(data==null)return;
            for(int i=0;i<Effects.Length;i++)
            {
                try
                {
                    var status=data.GetSheet<Lumina.Excel.Sheets.Status>().GetRow(StatusIds[i]);
                    icons[i]=GameIcon.Load(data,checked((int)status.Icon));
                }
                catch(Exception){ /* Older sheets may omit a status. */ }
                if(icons[i]!=null)continue;
                try { icons[i]=GameIcon.LoadAction(data,Effects[i]); }
                catch(Exception){ /* Show a short text fallback if both textures are absent. */ }
            }
        }

        protected override long KeyAppearance(double now)
        {
            if(editing)return -1;
            long key=0;
            lock(model)
                for(int i=0;i<Effects.Length;i++)
                {
                    left[i]=model.Virtual.TargetLeft(Effects[i],now);
                    key=key*64+(long)Math.Ceiling(left[i]);
                }
            return key;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            if(DrawIfHidden(g))return;
            g.ScaleTransform(Width/(float)RowWidth,Height/(float)RowHeight);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            int x=2;
            using(var outline=new Pen(Color.FromArgb(14,18,21),2.5f){LineJoin=LineJoin.Round})
            using(var mint=new SolidBrush(Color.FromArgb(167,244,192)))
            {
                for(int i=0;i<Effects.Length;i++)
                {
                    int seconds=editing ? (i==0?9:i==1?28:i==2?0:17) : (int)Math.Ceiling(left[i]);
                    if(seconds<=0)continue;
                    var icon=icons[i];
                    if(icon!=null)
                    {
                        // Keep the square body of the 48x64 status texture, including its bezel.
                        var src=icon.Height>icon.Width
                            ? new Rectangle(0,icon.Width/6,icon.Width,icon.Width)
                            : new Rectangle(0,0,icon.Width,icon.Height);
                        g.DrawImage(icon,new Rectangle(x,0,36,36),src,GraphicsUnit.Pixel);
                    }
                    else
                    {
                        using(var font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel))
                            g.DrawString(Virtual658.Name(Effects[i]),font,Brushes.White,x+1,8);
                    }
                    using(var path=new GraphicsPath())
                    using(var transform=new Matrix())
                    {
                        path.AddString(seconds.ToString(),digits,(int)FontStyle.Regular,21,Point.Empty,StringFormat.GenericTypographic);
                        var bounds=path.GetBounds();
                        transform.Translate(x+18-bounds.X-bounds.Width/2,34-bounds.Y);
                        path.Transform(transform);
                        g.DrawPath(outline,path);
                        g.FillPath(mint,path);
                    }
                    x+=40;
                }
            }
            if(editing)g.DrawRectangle(Pens.Aquamarine,0,0,RowWidth-1,RowHeight-1);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                digits.Dispose();
                foreach(var icon in icons)icon?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
