using System;
using System.Drawing;
using System.Windows.Forms;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal abstract class EwLayoutForm : Form
    {
        internal const uint PanelId=0;
        internal const uint TickId=1;
        internal const uint ElementId=2;
        internal const uint PpsId=3;
        internal const uint VirtualId=4;
        internal const uint TargetId=5, TrialSharpId=6;
        protected bool FloatingSharp=>id==3574 && model?.Virtual!=null;
        protected static readonly Color KeyColor=Color.FromArgb(2,1,4);
        private bool Slot => id==153 || id==7420 || id==3574;
        private CheckBox visibility;
        internal bool ShownInPlay { get; private set; }=true;
        internal void BindVisibility(Func<string,CheckBox> resolve)
        {
            string name;
            switch(id)
            {
                case PanelId: name="EwClock"; ShownInPlay=model.ShowClock; break;
                case TickId: name="EwTickHud"; ShownInPlay=model.TickHud; break;
                case ElementId: name="EwElementHud"; ShownInPlay=model.ElementHud; break;
                case PpsId: name="EwPpsHud"; break;
                case 7420: name="EwThunder4Hud"; ShownInPlay=model.Thunder4Hud; break;
                case 25797: name="EwCastHud"; ShownInPlay=model.CastHud; break;
                case 153: name="EwKeyHud"; ShownInPlay=model.KeyHud; break;
                case 3574: name="EwSharpHud"; ShownInPlay=model.SharpHud; break;
                default: return;
            }
            visibility=resolve(name);
        }

        protected bool DrawIfHidden(Graphics g)
        {
            if (!editing || ShownInPlay) return false;
            g.Clear(Color.FromArgb(45,27,38));
            using(var pen=new Pen(Color.Salmon,2))
                g.DrawRectangle(pen,1,1,Width-2,Height-2);
            string name=id==PanelId?"面板":id==TickId?"跳蓝":id==ElementId?"冰火":id==PpsId?"PPS":id==25797?"咏唱":id==153?"暴雷":id==7420?"霹雷":"激情";
            if (id==VirtualId) name="独立技能栏";
            if (id==TargetId) name="目标状态";
            var label=Width<120?name+"\n隐藏":name+"已隐藏 · 中键恢复";
            using(var font=new Font("Microsoft YaHei UI",Math.Max(8,Math.Min(13,Width/3)),FontStyle.Regular,GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(label,font,Brushes.MistyRose,ClientRectangle,format);
            return true;
        }
        protected long previousKey=-1;
        protected virtual long KeyAppearance(double now) => -1;
        protected readonly uint id;
        protected readonly Legacy658 model;
        private readonly Action<uint,Rectangle> save;
        protected readonly bool bar;
        private Rectangle? saved;
        private Rectangle area,original;
        protected Point dragStart;
        protected bool editing,dragging;
        private bool resizing;
        protected double clock;
        protected const int SizePx=50, BarWidth=244;

        protected EwLayoutForm(uint key,Legacy658 state,Rectangle? initial,Action<uint,Rectangle> commit)
        {
            id=key;
            bar=id==25797;
            model=state;
            saved=initial;
            save=commit;
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;
            TopMost=true;
            DoubleBuffered=true;
            Cursor=Cursors.SizeAll;
        }

        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams
        {
            get
            {
                var p=base.CreateParams;
                p.ExStyle|=0x08000000|0x80000|0x80; // no activation, layered, tool window
                if (!editing && id!=VirtualId && !FloatingSharp) p.ExStyle|=0x20;
                return p;
            }
        }

        internal static Rectangle Fit(uint key,Rectangle? bounds,Rectangle client)
        {
            if(key==TargetId)
            {
                int w=Math.Min(client.Width,Math.Max(78,Math.Min(260,bounds?.Width??EwTargetForm.RowWidth)));
                int h=Math.Min(client.Height,(int)Math.Round(w*(double)EwTargetForm.RowHeight/EwTargetForm.RowWidth));
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??(client.Width/2+192)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??((int)(client.Height*.16)-h/2)));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            if (key==VirtualId)
            {
                int w=Math.Min(client.Width,Math.Max(356,Math.Min(820,bounds?.Width??516)));
                int h=Math.Min(client.Height,(int)Math.Round(w*376.0/516));
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??((client.Width-w)/2)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??((int)(client.Height*.76)-h-44)));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            if (key==PpsId)
            {
                int w=Math.Min(client.Width,Math.Max(108,Math.Min(390,bounds?.Width??142)));
                int h=Math.Min(client.Height,(int)Math.Round(w*32.0/142));
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??(client.Width-w-28)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??36));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            if (key==ElementId)
            {
                int w=Math.Min(client.Width,Math.Max(32,Math.Min(144,bounds?.Width??56)));
                int h=(int)Math.Round(w*38.0/56);
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??((int)(client.Width*.79)-w/2)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??((int)(client.Height*.32)-h/2)));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            if (key==TickId)
            {
                int w=Math.Max(1,Math.Min(Math.Min(680,client.Width),Math.Max(130,bounds?.Width??208)));
                int h=Math.Min(client.Height,(int)Math.Round(w*20.0/208));
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??((client.Width-w)/2)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??((int)(client.Height*.76)-63)));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            if (key==PanelId)
            {
                int cap=Math.Min(840,Math.Min(client.Width,client.Height*21/13));
                int w=Math.Min(cap,Math.Max(210,bounds?.Width??357));
                int h=(int)Math.Round(w*13.0/21);
                int px=Math.Max(0,Math.Min(client.Width-w,bounds?.X??((client.Width-w)/2)));
                int py=Math.Max(0,Math.Min(client.Height-h,bounds?.Y??34));
                return new Rectangle(client.X+px,client.Y+py,w,h);
            }
            bool cast=key==25797;
            int initial=cast?BarWidth:SizePx;
            int limit=Math.Min(cast?520:108,Math.Min(client.Width,cast?client.Height*BarWidth/SizePx:client.Height));
            int width=Math.Min(limit,Math.Max(cast?150:26,bounds?.Width??initial));
            int height=cast?(int)Math.Round(width*SizePx/(double)BarWidth):width;
            int x=bounds?.X??(client.Width/2+(cast?-width/2:key==153?-width-5:key==7420?5:width+15));
            int middle=(int)(client.Height*.76);
            int y=bounds?.Y??((cast ? middle : Math.Min((int)(client.Height*.665),middle-106))-height/2);
            if(key==TrialSharpId && !bounds.HasValue)
            {
                x=client.Width/2-BarWidth/2-width-16;
                y=middle-height/2;
            }
            x=Math.Max(0,Math.Min(client.Width-width,x));
            y=Math.Max(0,Math.Min(client.Height-height,y));
            return new Rectangle(client.Left+x,client.Top+y,width,height);
        }

        // Saved icon rectangles stay anchored on the 50px face. Only the layered
        // window grows above/below it to support native-style overhanging text.
        private Rectangle WindowFor(Rectangle face)
        {
            if(!Slot) return face;
            return new Rectangle(face.Left,face.Top-(int)Math.Round(face.Width*.12),face.Width,(int)Math.Round(face.Width*1.26));
        }
        private Rectangle FaceBounds => !Slot?Bounds:new Rectangle(Left,Top+(int)Math.Round(Width*.12),Width,Width);

        internal void Present(Rectangle client,bool edit,double now)
        {
            if (editing!=edit)
            {
                EndMove();
                editing=edit;
                if (IsHandleCreated) RecreateHandle();
            }
            if (area!=client || Bounds.IsEmpty)
            {
                area=client;
                var bounds=saved;
                if(id==TickId && model.Virtual!=null && !bounds.HasValue)
                    bounds=new Rectangle((area.Width-208)/2,(int)(area.Height*.936),208,20);
                if (id==PanelId && !bounds.HasValue) bounds=new Rectangle((area.Width-Width)/2,Height*2/13,Width,Height);
                Bounds=WindowFor(Fit(FloatingSharp?TrialSharpId:id,bounds,area));
            }
            if(id==VirtualId && model.Virtual!=null) model.Virtual.Editing=edit;
            clock=now;
            if (visibility!=null && !visibility.IsDisposed) ShownInPlay=visibility.Checked;
            if (!editing && !ShownInPlay) { if(Visible) Hide(); return; }
            bool show=!bar || editing;
            if(id==TargetId && !editing)
                lock(model) show=model.Virtual!=null && model.Virtual.HasTargetEffect(now);
            if (id==ElementId && !editing)
                lock(model) show=model.Element!=0 && model.Expires>Math.Max(now,model.Time);
            if (bar && !show)
                lock(model) show=EwHudPiece.CastVisible(model.LastSpell,model.CastLength,model.CastEnd-Math.Max(now,model.Time));
            if (!show) { if (Visible) Hide(); return; }
            if (!Visible) { Show(); previousKey=-1; }
            var key=KeyAppearance(now);
            if (key>=0 && key==previousKey) return;
            previousKey=key;
            Invalidate();
        }

        internal void SuspendHud()
        {
            EndMove();
            if(id==VirtualId && model.Virtual!=null) model.Virtual.Editing=false;
            if (Visible) Hide();
            area=Rectangle.Empty;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (editing && !dragging && e.Button==MouseButtons.Middle)
            {
                ShownInPlay=!ShownInPlay;
                if (visibility!=null && !visibility.IsDisposed) visibility.Checked=ShownInPlay;
                Invalidate();
                return;
            }
            if (!editing || (e.Button!=MouseButtons.Left && e.Button!=MouseButtons.Right)) return;
            original=FaceBounds;
            dragStart=MousePosition;
            resizing=e.Button==MouseButtons.Right;
            dragging=true;
            Capture=true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            var point=MousePosition;
            int dx=point.X-dragStart.X, dy=point.Y-dragStart.Y;
            var r=original;
            r.Offset(-area.X,-area.Y);
            if (resizing) r.Width+=dx;
            else r.Offset(dx,dy);
            Bounds=WindowFor(Fit(id,r,area));
        }

        protected override void OnMouseUp(MouseEventArgs e) => EndMove();
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) EndMove();
            base.OnMouseCaptureChanged(e);
        }

        private void EndMove()
        {
            if (!dragging) return;
            dragging=false;
            Capture=false;
            if (FaceBounds==original || area.IsEmpty) return;
            var relative=FaceBounds;
            relative.Offset(-area.Left,-area.Top);
            saved=relative;
            save?.Invoke(FloatingSharp?TrialSharpId:id,relative);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) dragging=false;
            base.Dispose(disposing);
        }
    }
}
