using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Diagnostics;
using System.Numerics;
namespace EnochianKeys;

// Per-frame overlay only. No persistent UI nodes or changes to the hotbar.
internal sealed class ThunderFrames(IGameGui gui,IPluginLog log)
{
    private readonly string[] names=Enumerable.Range(0,10).Select(i=>i==0?"_ActionBar":"_ActionBar"+i.ToString("00")).ToArray();
    private bool failed,reported;
    internal unsafe void Draw(bool active)
    {
        if(!active || failed)return;
        try
        {
            var ui=UIModule.Instance();
            if(ui==null)return;
            var bars=ui->GetRaptureHotbarModule();
            if(bars==null)return;
            var offset=ImGui.GetMainViewport().Pos;
            float phase=ProcDash.Phase(Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);
            foreach(var name in names)
            {
                var bar=gui.GetAddonByName<AddonActionBarBase>(name,1);
                if(bar==null || !bar->IsVisible || bar->IsCrossHotbar || bar->RaptureHotbarId>=10 || bar->DragDropInProgress)continue;
                int count=Math.Min(12,Math.Min((int)bar->SlotCount,bar->ActionBarSlotVector.Count));
                for(int i=0;i<count;i++)
                {
                    var slot=bars->GetSlotById(bar->RaptureHotbarId,(uint)i);
                    if(slot==null || slot->CommandType!=RaptureHotbarModule.HotbarSlotType.Action || !ProcDash.IsThunder(slot->CommandId))continue;
                    ref var visual=ref bar->ActionBarSlotVector[i];
                    var drag=visual.ComponentDragDrop;
                    var icon=drag==null?null:drag->AtkComponentIcon;
                    if(icon==null && visual.Icon!=null)icon=visual.Icon->GetAsAtkComponentIcon();
                    if(icon==null || icon->IconImage==null || icon->IconId==0 ||
                       (icon->Flags&(IconComponentFlags.IsBeingDragged|IconComponentFlags.IsIconLoading))!=0)continue;
                    var img=icon->IconImage;
                    if(!img->IsVisible())continue;
                    FFXIVClientStructs.FFXIV.Common.Math.Bounds box=default;
                    img->GetBounds(&box);
                    var size=new Vector2(box.Size.X,box.Size.Y);
                    if(!Valid(size))size=new Vector2(img->Width,img->Height)*bar->Scale;
                    var pos=new Vector2(img->ScreenX,img->ScreenY);
                    if(!Valid(size) || !float.IsFinite(pos.X+pos.Y))continue;
                    Render(offset+pos,size,phase);
                    if(!reported)
                    {
                        reported=true;
                        log.Information($"V144 雷云 {name} [{i+1}] action={slot->CommandId} pos={pos} size={size} HUD={bar->Scale}");
                    }
                }
            }
        }
        catch(Exception ex)
        {
            failed=true;
            log.Error(ex,"雷云边框已暂停。热键和亮暗同步继续运行。");
        }
    }
    private static bool Valid(Vector2 size)=>size.X is >=12 and <=200 && size.Y is >=12 and <=200;
    private static void Render(Vector2 pos,Vector2 size,float phase)
    {
        var draw=ImGui.GetBackgroundDrawList();
        float k=Math.Clamp(size.X/48f,.6f,3f);
        for(int edge=0;edge<4;edge++)
            for(int j=0;j<=5;j++)
            {
                if(!ProcDash.Segment(j,phase,out float a,out float b))continue;
                var from=pos+size*ProcDash.Point(edge,a);
                var to=pos+size*ProcDash.Point(edge,b);
                draw.AddLine(from,to,0xAC002861u,5*k);
                draw.AddLine(from,to,0xFF1291FFu,3.4f*k);
                draw.AddLine(from,to,0xFF92F4FFu,1.8f*k);
            }
    }
}
