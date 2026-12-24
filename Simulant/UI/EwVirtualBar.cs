using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal sealed class EwVirtualBar : EwLayoutForm
    {
        [DllImport("user32.dll", SetLastError=true)]
        private static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll")] private static extern int GetMessageTime();

        private readonly Virtual658 trial;
        private readonly Bitmap[] images=new Bitmap[32];
        private readonly bool[] registered=new bool[4];
        private readonly Font title=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
        private readonly Font small=new Font("Microsoft YaHei UI",12,GraphicsUnit.Pixel);
        private readonly Font digits=new Font("Consolas",14,FontStyle.Bold,GraphicsUnit.Pixel);
        private string conflict="";
        private int hovered=-1;
        private int painted=-1;
        internal EwVirtualBar(Legacy658 state,Rectangle? initial,Action<uint,Rectangle> save)
            : base(VirtualId,state,initial,save)
        {
            trial=state.Virtual;
            Text="昨日天语 · 虚拟栏";
            ClientSize=new Size(516,376);
            BackColor=Color.FromArgb(16,21,34);
            // EwLayoutForm requests WS_EX_LAYERED. A non-default Opacity makes WinForms
            // initialize the layer on creation and after each edit-mode handle rebuild.
            Opacity=.995;
            Cursor=Cursors.Hand;
            for (int i=0;i<32;i++)
            {
                try
                {
                    var data=GameDataService.Instance;
                    if (data!=null) images[i]=Virtual658.Slots[i]==Virtual658.Sharp ? GameIcon.Load(data,2657) : GameIcon.LoadAction(data,Virtual658.Slots[i]);
                }
                catch(Exception) { } // Decorative only. The text buttons always work.
            }
        }

        internal static bool Parse(string text,out uint mods,out uint code)
        {
            mods=code=0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts=text.Trim().ToUpperInvariant().Split('+');
            for (int i=0;i<parts.Length-1;i++)
            {
                var s=parts[i].Trim();
                uint bit=s=="CTRL"?2u:s=="SHIFT"?4u:s=="ALT"?1u:0;
                if (bit==0 || (mods & bit)!=0) return false;
                mods|=bit;
            }
            var key=parts[parts.Length-1].Trim();
            if (key.Length==1 && (key[0]>='A' && key[0]<='Z' || key[0]>='0' && key[0]<='9') && (mods & 3)!=0)
                code=key[0];
            else if (key.StartsWith("F") && int.TryParse(key.Substring(1),out int fn) && fn>=1 && fn<=11)
                code=(uint)(111+fn);
            // Never claim layout modifiers, common window controls or naked typing keys.
            return code!=0 && (mods&3)!=3 && !(code==115 && (mods&1)!=0) &&
                !(mods==2 && (code=='C'||code=='V'||code=='X'||code=='Z'||code=='A'));
        }

        internal static bool ParseSharp(string text,out uint mods,out uint code)
        {
            if (Parse(text,out mods,out code))return true;
            if(string.IsNullOrWhiteSpace(text))return false;
            string key=text.Trim().ToUpperInvariant();
            mods=0;code=0;
            if(key.StartsWith("SHIFT+")){mods=4;key=key.Substring(6);}
            if(key.Length!=1 || !(key[0]>='A'&&key[0]<='Z'||key[0]>='0'&&key[0]<='9'))return false;
            code=key[0];return true;
        }

        private void ReleaseBindings()
        {
            for (int i=0;i<4;i++)
                if (registered[i])
                {
                    if (IsHandleCreated) UnregisterHotKey(Handle,200+i);
                    registered[i]=false;
                }
        }
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateBindings();
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            painted=-1;
            UpdateBindings();
        }
        private void UpdateBindings()
        {
            ReleaseBindings();
            if (!IsHandleCreated || !Visible || editing || trial?.Bindings==null || !trial.Active) return;
            if(trial.Bridge)
            {
                conflict=!string.IsNullOrWhiteSpace(trial.Bindings[0]) && !ParseSharp(trial.Bindings[0],out _,out _)?"激情（键位格式无效）":"";
                return;
            }
            conflict="";
            for (int i=0;i<4;i++)
            {
                string binding=trial.Bindings[i];
                if (string.IsNullOrWhiteSpace(binding)) continue;
                if (Parse(binding,out var mods,out var key))
                    registered[i]=RegisterHotKey(Handle,200+i,mods|0x4000u,key); // no auto-repeat
                if (!registered[i]) conflict+=Virtual658.Name(Virtual658.Quick[i])+" ";
            }
            model.Trace?.Invoke("V14 bindings unavailable="+(conflict==""?"none":conflict));
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            ReleaseBindings();
            base.OnHandleDestroyed(e);
        }
        private void Input(int index,string source)
        {
            if (!Visible || editing || !trial.Active) return;
            int age=unchecked(Environment.TickCount-GetMessageTime());
            trial.Submit?.Invoke(source=="key"?Virtual658.Quick[index]:Virtual658.Slots[index],source,Math.Max(0,age));
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg==0x21) { m.Result=(IntPtr)3; return; } // MA_NOACTIVATE
            if (m.Msg==0x312)
            {
                int i=m.WParam.ToInt32()-200;
                if (i>=0 && i<4 && registered[i]) Input(i,"key");
                return;
            }
            base.WndProc(ref m);
        }
        private int Hit(Point pt)
        {
            int x=pt.X*516/Math.Max(1,Width)-13;
            int y=pt.Y*376/Math.Max(1,Height)-39;
            return x>=0 && x<504 && x%63<50 && y>=0 && y<296 && y%74<70 ? (y/74)*8+x/63 : -1;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (editing) { base.OnMouseDown(e); return; }
            int i=Hit(e.Location);
            if(e.Button==MouseButtons.Right && i>=0 && Virtual658.Slots[i]==155)trial.SetAnchor=true;
            if (e.Button==MouseButtons.Left && i>=0) Input(i,"mouse");
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            hovered=Hit(e.Location);
            Cursor=editing?Cursors.SizeAll:hovered>=0?Cursors.Hand:Cursors.Default;
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hovered=-1; base.OnMouseLeave(e); }
        private struct Face
        {
            internal uint Id;
            internal int Price,Charges;
            internal double Remaining,Ratio,Duration;
            internal bool Disabled,Proc,Queued,Gcd;
        }
        private readonly Face[] faces=new Face[32];
        private static string SecondsLabel(double s)=>s>0?Math.Ceiling(s).ToString():"—";
        private static string Cost(uint id,int price)=>id==162||id==16505?"全部":price==0?"":price.ToString();
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            if(DrawIfHidden(g))return;
            g.ScaleTransform(Width/516f,Height/376f);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            double now,remain,gcd,start,dot,field,tc;
            decimal pps;
            int mp,queued,fired,starts,hearts,poly,triple;
            bool inside;
            string notice;
            uint pending;
            lock(model)
            {
                now=Math.Max(clock,model.Time);
                pps=model.Pps;mp=model.Mp;pending=trial.PendingDisplay;
                remain=Math.Max(0,(pending==0?trial.Ready(153):trial.Due)-now);
                gcd=trial.GcdNow;notice=trial.Notice;
                starts=trial.Starts;start=trial.LastStart;fired=trial.Fired;queued=trial.Queued;
                dot=model.DotLeft;field=trial.FieldLeft;inside=trial.InLey;
                hearts=model.Hearts;poly=model.Poly;triple=trial.TripleStacks;tc=model.ThunderEnd-model.Time;
                for(int i=0;i<faces.Length;i++)
                {
                    uint id=trial.Plan(Virtual658.Slots[i]);
                    bool spell=Virtual658.Gcd(id);
                    int charges=id==Virtual658.Sharp?model.Charges:id==Virtual658.Triple?trial.TripleCharges:-1;
                    double cd=trial.Cd(id,true);
                    bool proc=(Legacy658.IsThunder(id)&&model.ThunderProc)||(id==152&&model.FireProc)||
                        (id==25797&&model.Paradox)||(id==162&&model.EnhancedFlare);
                    faces[i]=new Face{Id=id,Charges=charges,Price=trial.Price(id),Remaining=cd,Gcd=spell,
                        Ratio=cd/(spell?Math.Max(.1,model.GcdLength):Virtual658.Total(id)),
                        Duration=trial.Buff(id),Disabled=trial.Check(id)!=null,
                        Proc=proc,Queued=pending==Virtual658.Slots[i]};
                }
            }
            using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            using(var shade=new SolidBrush(Color.FromArgb(156,8,11,25)))
            using(var edge=new Pen(Color.Aquamarine,2))
            using(var line=new Pen(Color.FromArgb(58,72,97)))
            using(var header=new SolidBrush(Color.FromArgb(28,38,58)))
            {
                g.FillRectangle(header,0,0,516,31);
                g.DrawString("昨日天语",title,Brushes.AliceBlue,10,6);
                g.DrawString("6.58",digits,Brushes.LightSteelBlue,78,8);
                g.DrawString("MP "+mp,digits,Brushes.LightSkyBlue,131,8);
                g.DrawString("GCD "+gcd.ToString("F2"),digits,inside?Brushes.Aquamarine:Brushes.WhiteSmoke,224,8);
                g.DrawString("三连 "+triple,small, triple>0?Brushes.Gold:Brushes.LightSteelBlue,315,7);
                string link=trial.Bridge?trial.LinkStatus:"备用热键";
                g.DrawString(link,small,trial.Linked?Brushes.Aquamarine:Brushes.Wheat,new RectangleF(383,3,120,24),center);
                for(int i=0;i<32;i++)
                {
                    var f=faces[i];
                    int x=13+(i%8)*63,y=39+(i/8)*74;
                    var save=g.Save();
                    g.TranslateTransform(x,y);
                    string name=Virtual658.Name(f.Id);
                    var img=images[f.Id==25797?4:i];
                    if(img!=null)g.DrawImage(img,0,0,50,50);
                    else
                    {
                        g.FillRectangle(Brushes.MidnightBlue,0,0,50,50);
                        g.DrawString(name,small,Brushes.White,new RectangleF(0,4,50,32),center);
                    }
                    if(f.Disabled)g.FillRectangle(shade,0,0,50,50);
                    EwHudPiece.Cooldown(g,EwHudPiece.CooldownFrame(f.Ratio),f.Charges<=0);
                    EwHudPiece.Frame(g,i==hovered || f.Proc || f.Duration>0,f.Proc,now);
                    if(f.Queued)g.DrawRectangle(edge,-2,-2,53,53);
                    if(f.Duration>0)EwHudPiece.Label(g,SecondsLabel(f.Duration),digits,Color.Aquamarine,48,0,true);
                    if(!f.Gcd && f.Remaining>0)
                        EwHudPiece.Label(g,SecondsLabel(f.Remaining),digits,Color.White,1,37);
                    if(f.Charges>=0)EwHudPiece.Label(g,f.Charges.ToString(),title,f.Charges==0?Color.Salmon:Color.Gold,49,36,true);
                    if(f.Gcd)
                        EwHudPiece.Label(g,Cost(f.Id,f.Price),digits,mp<f.Price?Color.Salmon:Color.Plum,1,37);
                    g.DrawString(name,small,f.Queued?Brushes.Aquamarine:f.Proc?Brushes.Gold:f.Disabled?Brushes.SlateGray:Brushes.WhiteSmoke,
                        new RectangleF(-5,52,60,18),center);
                    g.Restore(save);
                }
                bool open=remain>0 && remain<=.5;
                g.FillRectangle(header,0,335,516,41);
                g.DrawLine(line,0,335,516,335);
                if(remain>0)g.FillRectangle(open?Brushes.SpringGreen:Brushes.CornflowerBlue,0,333,516f*(float)Math.Min(1,remain/gcd),3);
                g.DrawString("灵极心 "+hearts+"    通晓 "+poly+"    雷 "+SecondsLabel(dot)+"    雷云 "+SecondsLabel(tc)+"    魔纹 "+SecondsLabel(field),small,
                    Brushes.LightSkyBlue,9,337);
                g.DrawString("出队 "+fired+"/"+queued,small,Brushes.LightSteelBlue,406,337);
                string state=pending!=0?"排队 · "+Virtual658.Name(pending):open?"可预输入":notice;
                if(editing)state="左拖移动   ·   右拖缩放   ·   中键隐藏";
                else if(conflict!="")state="仅点击  "+conflict;
                else if(hovered>=0 && faces[hovered].Id==155)state="右键在当前位置标记以太步落点";
                g.DrawString(state,small,open||pending!=0?Brushes.Aquamarine:Brushes.White,9,355);
                g.DrawString(inside?"魔纹内":field>0?"魔纹外":"",small,inside?Brushes.Aquamarine:Brushes.Salmon,268,355);
                g.DrawString("PPS "+pps.ToString("F2"),digits,Brushes.Aquamarine,398,356);
            }
            if(!editing && starts!=painted)
            {
                if(painted<0)model.Trace?.Invoke($"V1431 bar painted size={Width}x{Height} linked={trial.Linked}");
                painted=starts;
                if(starts==0)return;
                var age=(trial.Clock?.Invoke()??clock)-start;
                model.Trace?.Invoke($"V14 paint index={starts} startToPaintMs={age*1000:F3}");
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseBindings();
                foreach(var image in images) image?.Dispose();
                title.Dispose(); small.Dispose(); digits.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
