using EnochianKeys;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
unsafe class Program {
    static int n;
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);n++;}
    static void Main(){
        foreach(uint id in new uint[]{153,144,36986,7420,7447,36987}) Check(ProcDash.IsThunder(id),"Thunder");
        foreach(uint id in new uint[]{3574,25880,3577,156,0}) Check(!ProcDash.IsThunder(id),"not Thunder");
        for(int edge=0;edge<4;edge++){
            var d=ProcDash.Point(edge,.1f)-ProcDash.Point(edge,.2f);
            Check(edge switch{0=>d.X<0,1=>d.Y>0,2=>d.X>0,_=>d.Y<0},"counterclockwise");
        }
        for(int frame=0;frame<121;frame++){
            float sum=0,phase=ProcDash.Phase(frame/60d);
            for(int j=0;j<=5;j++)if(ProcDash.Segment(j,phase,out float start,out float end))sum+=end-start;
            Check(Math.Abs(sum-.52f)<.00001f,"constant dash length at corners");
        }
        var life=new IAddonLifecycle();
        var slots=stackalloc RaptureHotbarModule.Slot[12];
        var images=stackalloc Image[12];
        var icons=stackalloc AtkComponentIcon[12];
        var drags=stackalloc AddonActionBarBase.Drag[12];
        var visuals=stackalloc AddonActionBarBase.Visual[12];
        var b=new RaptureHotbarModule{Slots=slots};
        var ui=new UIModule{Bars=&b};UIModule.Self=&ui;
        var bar=new AddonActionBarBase{SlotCount=12,ActionBarSlotVector=new(){Count=12,Slots=visuals}};
        var gui=new IGameGui{Bar=(nint)(&bar)};
        var args=new AddonArgs{AddonName="_ActionBar",Bar=gui.Bar};
        var view=new HotbarView(life,gui,new IPluginLog());
        void Event(AddonEvent e)=>life.Frame(e,args);
        uint[] ids={3577,141,154,152,153,16505,16507,158,7561,7421,141,999};
        var session=new BarClient.Session{Tints=ids.Take(10).ToDictionary(x=>x,x=>x!=3577&&x!=16505)};
        for(int i=0;i<12;i++){
            slots[i]=new(){CommandId=ids[i]};images[i]=default;
            icons[i]=new(){IconId=ids[i]+1,IconImage=images+i};
            drags[i]=new(){AtkComponentIcon=icons+i};visuals[i]=new(){ComponentDragDrop=drags+i};
        }
        slots[10].CommandType=RaptureHotbarModule.HotbarSlotType.Macro;
        var variants=new uint[]{144,153,36986,7447,7420,36987};
        var t=new BarClient.Session{Tints=variants.ToDictionary(id=>id,id=>id!=7420)};
        for(int i=0;i<6;i++){
            slots[i].CommandId=variants[i];icons[i].IconId=i<3?2673u:2674u;
            icons[i].SetIconImageDisableState(false);
        }
        slots[6].CommandId=153;icons[6].IconId=459;
        slots[7].CommandId=7420;icons[7].IconId=2662;
        slots[8].CommandId=153;icons[8].IconId=2674;
        slots[10].CommandId=144;icons[10].IconId=2673;
        view.Update(t);
        for(int n=0;n<100;n++){
            Event(AddonEvent.PostUpdate);Event(AddonEvent.PreDraw);
        }
        for(int i=0;i<6;i++){
            Check(icons[i].IconId==(i<3?459u:2662u) && icons[i].Loads==1,"both high icons replaced once");
            Check(slots[i].CommandId==variants[i],"saved command unchanged");
        }
        Check(images[4].MultiplyRed==50 && images[3].MultiplyRed==100,"tint on replacement");
        Check(icons[6].Loads==0 && icons[7].Loads==0,"pre-92 icons unchanged");
        Check(icons[8].Loads==0 && icons[10].Loads==0,"unrelated texture or macro ignored");
        icons[1].IconId=2673;Event(AddonEvent.PostRequestedUpdate);
        Check(icons[1].IconId==459 && icons[1].Loads==2,"native refresh");
        icons[2].IconId=111;slots[2].CommandId=141;
        icons[5].Flags=IconComponentFlags.IsIconLoading;
        view.Update(null);
        Check(icons[0].IconId==2673 && icons[1].IconId==2673 && icons[3].IconId==2674 && icons[4].IconId==2674,"pause restores both");
        Check(images[4].MultiplyRed==100 && icons[2].IconId==111,"restore tint, preserve reused slot");
        Check(icons[5].IconId==2662,"loading deferred");
        icons[5].Flags=0;view.Update(null);Check(icons[5].IconId==2674,"loading finished");
        view.Update(t);Event(AddonEvent.PostUpdate);
        bar.DragDropInProgress=true;view.Update(null);bar.DragDropInProgress=false;view.Update(null);
        Check(icons[1].IconId==2673 && icons[5].IconId==2674,"restore after drag");
        for(int i=0;i<12;i++){
            slots[i].CommandId=ids[i];icons[i].IconId=ids[i]+1;images[i]=default;
        }
        for(int load=0;load<5;load++){
            bool dark=load>0;
            for(int i=0;i<12;i++)icons[i].SetIconImageDisableState(dark);
            view.Update(session);
            for(int frame=0;frame<36;frame++){
                if(frame==8 || frame==20)for(int i=0;i<12;i++)icons[i].SetIconImageDisableState(dark);
                if(frame==11)session.Tints[3577]=true;
                if(frame==18)session.Tints[3577]=false;
                if(frame==28)images[3].MultiplyRed=images[3].MultiplyGreen=images[3].MultiplyBlue=50;
                if(frame==8)Event(AddonEvent.PostRequestedUpdate);
                Event(AddonEvent.PostUpdate);
                for(int i=0;i<10;i++)Check(images[i].MultiplyRed==(session.Tints[ids[i]]?100:50),"post-update");
                Event(AddonEvent.PreDraw);
                for(int i=0;i<10;i++)Check(images[i].MultiplyRed==(session.Tints[ids[i]]?100:50),"draw");
                for(int i=10;i<12;i++)Check(images[i].MultiplyRed==(dark?50:100),"macro/other untouched");
            }
            view.Update(null);
            Check(images[1].MultiplyRed==(dark?50:100),"session cleanup");
            Event(AddonEvent.PreFinalize);
        }
        view.Update(session);Event(AddonEvent.PostUpdate);Check(images[1].MultiplyRed==100,"re-enter");
        slots[1].CommandId=999;icons[1].SetIconImageDisableState(false);
        view.Dispose();
        Check(images[1].MultiplyRed==100 && images[2].MultiplyRed==50 && life.Count==0,"restore on unload and slot reuse");
        var lines=Dalamud.Bindings.ImGui.ImGui.Lines;
        var frames=new ThunderFrames(gui,new IPluginLog());
        slots[4].CommandId=36986;slots[7].CommandId=7420;slots[10].CommandId=153;
        for(int i=0;i<12;i++){
            images[i].Size=new(48,48);images[i].ScreenX=50*i;images[i].ScreenY=30;
        }
        frames.Draw(true);Check(lines.Count==0,"bar invisible");
        bar.IsVisible=true;frames.Draw(false);Check(lines.Count==0,"no proc");
        bar.DragDropInProgress=true;frames.Draw(true);Check(lines.Count==0,"bar drag");
        bar.DragDropInProgress=false;frames.Draw(true);
        Check(lines.Count>=240 && lines.Min(p=>p.X)==300 && lines.Max(p=>p.X)==498,"both Thunder frames, skip macro");
        Check(lines.Min(p=>p.Y)==230 && lines.Max(p=>p.Y)==278,"viewport offset");
        lines.Clear();images[4].Hidden=true;images[7].Size=new(72,72);images[7].ScreenY=50;
        frames.Draw(true);Check(lines.Min(p=>p.X)==450 && lines.Max(p=>p.Y)==322,"hide and scale");
        lines.Clear();bar.Scale=.75f;images[7].Size=default;images[7].Width=images[7].Height=48;
        frames.Draw(true);Check(lines.Max(p=>p.X)==486,"fallback");
        lines.Clear();icons[7].Flags=IconComponentFlags.IsBeingDragged;frames.Draw(true);
        Check(lines.Count==0,"dragged action skipped");
        Console.WriteLine($"PASS {n} simulated HUD checks: High Thunder and High Thunder II replacement, restoration, Thunder frames, position, scale, drag, five loads, refresh, dim flags, color-only reset, stance change, macros, slot reuse, cleanup");
    }
}
