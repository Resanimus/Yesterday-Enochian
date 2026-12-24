// 6.58 single-dummy timing comparison. No game input, no focus, no changes to hotbars.
using System;
using System.Drawing;
using System.Windows.Forms;
using Simulant.Core;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Runtime.PlayerActions.Jobs;

namespace Simulant.UI
{
    internal sealed class EwClockForm : EwLayoutForm
    {
        private readonly Font _font = new Font("Microsoft YaHei UI", 10f);
        private readonly Font _digits = new Font("Consolas", 10.5f, FontStyle.Bold);
        private readonly SolidBrush _ice = new SolidBrush(Color.FromArgb(88,174,255));
        private readonly SolidBrush _fire = new SolidBrush(Color.FromArgb(255,89,97));
        private readonly SolidBrush _gold = new SolidBrush(Color.FromArgb(255,215,124));
        private readonly SolidBrush _muted = new SolidBrush(Color.FromArgb(168,177,197));
        private readonly SolidBrush _mint = new SolidBrush(Color.FromArgb(109,225,210));
        private readonly SolidBrush _lilac = new SolidBrush(Color.FromArgb(199,167,252));
        private readonly SolidBrush _track = new SolidBrush(Color.FromArgb(58,65,86));
        private Legacy658 Model => model;
        internal EwClockForm(Legacy658 state,SimActionService actions) : this(state,actions,null,null) {}
        internal EwClockForm(Legacy658 state,SimActionService actions,Rectangle? initial,Action<uint,Rectangle> commit)
            : base(PanelId,state,initial,commit)
        {
            BackColor=Color.FromArgb(23,25,42);
            Opacity=.91;
            Text="6.58 · 单桩计时";
            int scale=_font.Height;
            ClientSize=new Size(scale*21,scale*13);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){_font.Dispose();_digits.Dispose();_ice.Dispose();_fire.Dispose();_gold.Dispose();_muted.Dispose();_mint.Dispose();_lilac.Dispose();_track.Dispose();}
            base.Dispose(disposing);
        }
        private void DrawRight(Graphics g,string text,Brush brush,float x,float y)
        {
            g.DrawString(text,_digits,brush,x-g.MeasureString(text,_digits).Width,y);
        }

        private void Row(Graphics g,float top,string name,double value,double length,Brush color,int divisions=1,string idle="—",string counter=null)
        {
            int s=_font.Height, y=(int)(top*s);
            int x=5*s, w=12*s, h=Math.Max(4,2*s/5);
            int middle=y+(s-h)/2;
            bool active=length>0;
            g.DrawString(name,_font,active?color:_muted,.65f*s,y);
            g.FillRectangle(_track,x,middle,w,h);
            if(active)
            {
                int filled=(int)Math.Round(w*Math.Max(0,Math.Min(1,value/length)));
                if(filled>0) g.FillRectangle(color,x,middle,filled,h);
                for(int i=1;i<divisions;i++)
                    g.FillRectangle(Brushes.MidnightBlue,x+w*i/divisions,middle,1,h);
            }
            DrawRight(g,active?(counter??value.ToString("F2")):idle,active?color:_muted,20.35f*s,y+1);
        }

        private void Proc(Graphics g,float left,string name,double seconds,Brush color)
        {
            int s=_font.Height;
            var ink=seconds>0?color:_muted;
            g.DrawString(name,_font,ink,s*left,8.65f*s);
            DrawRight(g,seconds>0?seconds.ToString("F1"):"—",ink,(left+5.1f)*s,8.65f*s+1);
        }

        // Each row uses the encounter clock. Completed casts clear immediately, even on a cancelled spell.
        internal static double Elapsed(double remaining,double length)
            => remaining>0 && length>0 ? Math.Max(0,length-remaining) : 0;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (DrawIfHidden(e.Graphics)) return;
            double now=clock,cast,gcd,cd,gd,tick,period,element,sharp,tc,fire,recharge,ley,fontCd;
            uint spell;
            decimal pps;
            bool sampled,paused,paradox;
            int mp,stance,charges,thunderCost,baseMs;
            lock(Model)
            {
                now=Math.Max(now,Model.Time);
                cast=Model.CastEnd-now; gcd=Model.GcdEnd-now;
                cd=Model.CastLength; gd=Model.GcdLength;
                tick=Model.TickIn-(now-Model.Time);
                period=Model.TickLength; paused=Model.TickPaused;
                element=Model.Expires-now; stance=Model.Element;
                mp=Model.Mp;spell=Model.LastSpell;
                paradox=Model.Paradox;
                thunderCost=Model.ThunderCost;
                baseMs=Model.ObservedBaseMs;
                pps=Model.Pps;
                sampled=Model.SampledGcd;
                sharp=Model.SharpEnd-now; tc=Model.ThunderEnd-now;
                fire=Model.FireEnd-now; charges=Model.Charges;
                recharge=Math.Max(0,Model.NextCharge-(now-Model.Time));
                ley=Math.Max(0,Model.LeyRemaining-(now-Model.Time));
                fontCd=Math.Max(0,Model.FontRemaining-(now-Model.Time));
            }
            int s=_font.Height;
            var g=e.Graphics;
            g.ScaleTransform(Width/(float)(21*s),Height/(float)(13*s));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString("MP",_digits,_mint,.65f*s,.4f*s);
            g.DrawString(mp.ToString(),_digits,Brushes.White,2.2f*s,.4f*s);
            g.DrawString("激情",_font,_muted,5.85f*s,.32f*s);
            DrawRight(g,charges+"/2",charges>0?_gold:_muted,9.95f*s,.4f*s);
            g.FillRectangle(_track,10.25f*s,.63f*s,3.2f*s,.31f*s);
            g.FillRectangle(_gold,10.25f*s,.63f*s,3.2f*s*(float)(1-Math.Min(30,recharge)/30),.31f*s);
            DrawRight(g,charges==2?"OK":recharge.ToString("F1"),_gold,16.2f*s,.4f*s);
            DrawRight(g,Model.Virtual==null?"R13.1":"R15.0 α",_muted,20.35f*s,.4f*s);
            g.FillRectangle(_track,.7f*s,1.49f*s,19.6f*s,1);
            bool casting=cast>0 && cd>0;
            string name=casting?(spell==25880?"催眠":((BlackMageActions.ActionId)spell).ToString()):"咏唱";
            Row(g,1.84f,name,Elapsed(cast,cd),casting?cd:0,_lilac,
                counter:Model.CountDown && casting ? cast.ToString("00.00") : null);
            if(casting)
            {
                int h=Math.Max(4,2*s/5);
                EwSlideFrame.Draw(g,5*s,(int)(1.84f*s)+(s-h)/2,12*s,h,cd,cast);
            }
            var mismatch=baseMs>0 && !Legacy658.GcdMatches(Model.BaseGcd,baseMs);
            Row(g,3.21f,gcd<=0?(mismatch?"实测 GCD":"基础 GCD"):Model.Virtual!=null?"本地 GCD":sampled?"GCD":"GCD 估算",gcd,gcd>0?gd:0,_mint,
                idle:mismatch?(baseMs/10/100.0).ToString("F2"):Model.BaseGcd>0?Model.BaseGcd.ToString("F2"):"装备");
            if(element<=0) stance=0;
            string phase=stance==0?"无属性":stance>0?"星极火":"灵极冰";
            var tint=stance==0?_muted:stance>0?_fire:_ice;
            g.DrawString(phase,_font,tint,.65f*s,4.53f*s);
            int gap=Math.Max(3,s/4);
            for(int i=0;i<3;i++)
            {
                int start=i*(12*s+gap)/3, end=(i+1)*(12*s+gap)/3-gap;
                g.FillRectangle(i<Math.Abs(stance)?tint:_track,5*s+start,(int)(4.78f*s),end-start,s/2);
            }
            DrawRight(g,Math.Abs(stance)+"/3",tint,20.35f*s,4.53f*s+1);
            Row(g,5.65f,"剩余",element,stance==0?0:15,tint);
            Row(g,6.98f,paused?"回蓝暂停":"跳蓝",Elapsed(tick,period),period,_ice,period==3?3:1);
            g.FillRectangle(_track,.7f*s,8.3f*s,19.6f*s,1);
            Proc(g,.65f,"激情",sharp,_gold);
            Proc(g,7.2f,"雷云",tc,_lilac);
            Proc(g,14.8f,"火苗",fire,_fire);
            g.FillRectangle(_track,.7f*s,9.94f*s,19.6f*s,1);
            g.DrawString("雷系",_font,_muted,.65f*s,10.22f*s);
            DrawRight(g,thunderCost+" MP",mp<thunderCost?_muted:thunderCost==0?_lilac:Brushes.White,7.1f*s,10.22f*s+1);
            bool castingFirePd = casting && spell==25797 && stance>0;
            string hint=castingFirePd?"火悖论  ·  咏唱中":!paradox||stance==0?"悖论  —":
                stance<0?"冰悖论  ·  瞬发":mp<1600?"火悖论  ·  缺蓝":"火悖论  ·  已就绪";
            g.DrawString(hint,_font,paradox||castingFirePd?tint:_muted,10.75f*s,10.22f*s);
            g.FillRectangle(_track,.7f*s,11.48f*s,19.6f*s,1);
            g.DrawString("魔纹",_font,_muted,.65f*s,11.78f*s);
            DrawRight(g,ley>0?Math.Ceiling(ley)+"s":"1/1",ley>0?_muted:_mint,6.0f*s,11.84f*s);
            g.DrawString("魔泉",_font,_muted,7.0f*s,11.78f*s);
            DrawRight(g,fontCd>0?Math.Ceiling(fontCd)+"s":"OK",fontCd>0?_muted:_mint,12.5f*s,11.84f*s);
            g.DrawString("PPS",_digits,_mint,13.5f*s,11.84f*s);
            DrawRight(g,pps.ToString("F2"),_mint,20.35f*s,11.84f*s);
            if(editing)
            {
                using(var pen=new Pen(_mint,2)) g.DrawRectangle(pen,1,1,21*s-2,13*s-2);
                using(var shade=new SolidBrush(Color.FromArgb(234,20,28,42)))
                    g.FillRectangle(shade,s,5.7f*s,19*s,1.65f*s);
                g.DrawString("左拖移动   右拖缩放   中键隐藏",_font,_mint,4*s,6*s);
            }
        }
    }
}
