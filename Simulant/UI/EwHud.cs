using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    // Pure presentation. No changes to the client's HUD, input routing or saved actions.
    internal sealed class EwHud : IDisposable
    {
        internal readonly Legacy658 Model;
        private readonly PluginHost host;
        private readonly List<EwLayoutForm> pieces=new List<EwLayoutForm>();
        private readonly Timer timer=new Timer { Interval=16 };
        private int? editSince;
        private int lastBounds;
        private Rectangle game;
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window,out Rectangle rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window,ref Point origin);

        internal EwHud(Legacy658 model,PluginHost owner,Func<string,CheckBox> option)
        {
            Model=model;
            host=owner;
            var cfg=host.Configuration;
            if (model.Virtual != null)
            {
                pieces.Add(new EwVirtualBar(model,cfg.EwVirtualBounds,host.SaveEwBounds));
                pieces.Add(new EwClockForm(model,host.PlayerActions,cfg.EwClockBounds,host.SaveEwBounds));
                pieces.Add(new EwTickForm(model,cfg.EwTickBounds,host.SaveEwBounds));
                pieces.Add(new EwElementForm(model,cfg.EwElementBounds,host.SaveEwBounds));
                pieces.Add(new EwTargetForm(model,cfg.EwTargetBounds,host.SaveEwBounds));
                Add(3574,cfg.EwTrialSharpBounds);
                Add(25797,cfg.EwCastBounds);
                timer.Tick+=Refresh;
                timer.Start();
                return;
            }
            // Hidden pieces remain reachable in layout mode even when all are off.
            pieces.Add(new EwClockForm(model,host.PlayerActions,cfg.EwClockBounds,host.SaveEwBounds));
            pieces.Add(new EwTickForm(model,cfg.EwTickBounds,host.SaveEwBounds));
            pieces.Add(new EwElementForm(model,cfg.EwElementBounds,host.SaveEwBounds));
            pieces.Add(new EwPpsForm(model,cfg.EwPpsBounds,host.SaveEwBounds));
            Add(25797,cfg.EwCastBounds);
            Add(153,cfg.EwThunderBounds);
            var t4=cfg.EwThunder4Bounds;
            if (!t4.HasValue && cfg.EwThunderBounds is Rectangle t3)
                t4=new Rectangle(t3.Right+(int)Math.Round(t3.Width*.08),t3.Y,t3.Width,t3.Width);
            Add(7420,t4);
            Add(3574,cfg.EwSharpBounds);
            foreach(var piece in pieces) piece.BindVisibility(option);
            timer.Tick+=Refresh;
            timer.Start();
        }

        private void Add(uint id,Rectangle? bounds)
        {
            var piece=new EwHudPiece(id,Model,bounds,host.SaveEwBounds);
            pieces.Add(piece);
            try { piece.LoadIcons(GameDataService.Instance); }
            catch(Exception ex) { EwTrace.Write($"[EW658] HUD icon {id} {ex.GetType().Name}"); }
        }

        private void Refresh(object sender,EventArgs args)
        {
            try
            {
                if (host.Disposed || host.PlayerActions.EncounterEntities?.Ew!=Model || !host.IsGameForeground ||
                    (Model.Virtual!=null && (!Model.Virtual.Active || !host.FirewallEnabled || host.IsSwitchingTerritory)))
                {
                    editSince=null;
                    game=Rectangle.Empty;
                    foreach(var part in pieces) part.SuspendHud();
                    timer.Interval=100;
                    return;
                }
                timer.Interval=16;
                int ticks=Environment.TickCount;
                if (game.IsEmpty || unchecked(ticks-lastBounds)>=200)
                {
                    var handle=GetForegroundWindow();
                    var origin=Point.Empty;
                    if (!GetClientRect(handle,out var area) || !ClientToScreen(handle,ref origin)
                        || area.Width<320 || area.Height<240 || !host.IsGameForeground)
                    {
                        foreach(var part in pieces) part.SuspendHud();
                        game=Rectangle.Empty;
                        return;
                    }
                    game=new Rectangle(origin,area.Size);
                    lastBounds=ticks;
                }
                // Only the two layout modifiers are sampled, only while the game is active.
                bool chord=GetAsyncKeyState(0x11)<0 && GetAsyncKeyState(0x12)<0;
                if (!chord) editSince=null;
                else if (!editSince.HasValue) editSince=ticks;
                bool edit=editSince.HasValue && unchecked(ticks-editSince.Value)>=350;
                double now=Model.Virtual?.Clock() ?? host.PlayerActions.EwNow;
                foreach(var part in pieces) part.Present(game,edit,now);
            }
            catch(Exception ex)
            {
                timer.Stop();
                foreach(var part in pieces) part.SuspendHud();
                EwTrace.Write($"[EW658] HUD stopped {ex.GetType().Name} {ex.Message}");
            }
        }

        public void Dispose()
        {
            timer.Dispose();
            foreach(var piece in pieces) piece.Dispose();
        }
    }

    internal sealed partial class EwHudPiece : EwLayoutForm
    {
        private Bitmap icon;
        private readonly Dictionary<uint,Bitmap> spells=new Dictionary<uint,Bitmap>();
        private readonly Font normal=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
        private readonly Font number=new Font("Arial",16,FontStyle.Regular,GraphicsUnit.Pixel);
        private readonly Font large=new Font("Arial",19,FontStyle.Bold,GraphicsUnit.Pixel);
        private static readonly Color Gold=Color.FromArgb(255,233,171);
        private static readonly Color Violet=Color.FromArgb(238,192,255);
        private static readonly Color Mint=Color.FromArgb(104,252,216);
        internal EwHudPiece(uint key,Legacy658 state,Rectangle? initial,Action<uint,Rectangle> commit) : base(key,state,initial,commit)
        {
            BackColor=Color.FromArgb(16,13,24);
            if(!bar) TransparencyKey=BackColor=KeyColor;
            Opacity=.995;
            Text="6.58 · "+(bar?"咏唱":id==153?"暴雷":id==7420?"霹雷":"激情咏唱");
        }

        internal void LoadIcons(GameDataService data)
        {
            // The retired 3574 row now points to the unused-action placeholder (786).
            icon=id==3574 ? GameIcon.Load(data,2657) : GameIcon.LoadAction(data,id);
            if (!bar) return;
            foreach(uint spell in new uint[]{141,142,152,153,154,159,162,3576,3577,7420,16505,25794,25795,25880})
            {
                try { spells[spell]=GameIcon.LoadAction(data,spell); }
                catch(Exception e) { EwTrace.Write($"[EW658] HUD icon {spell} {e.GetType().Name}"); }
            }
            EwTrace.Write($"[EW658] HUD cast icons={spells.Count+1}");
        }

        internal static bool CastVisible(uint spell,double duration,double remaining)
            => (spell==25880||Legacy658.IsSpell(spell)) && duration>0 && remaining>0 && remaining<=duration+.001;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                icon?.Dispose();
                foreach (var bitmap in spells.Values) bitmap.Dispose();
                spells.Clear();
                if (digits!=null) { foreach(var path in digits) path.Dispose(); digits=null; }
                normal.Dispose(); number.Dispose(); large.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
