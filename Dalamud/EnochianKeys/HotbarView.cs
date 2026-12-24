using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Manager=FFXIVClientStructs.FFXIV.Client.Game.ActionManager;
using ActionType=FFXIVClientStructs.FFXIV.Client.Game.ActionType;

namespace EnochianKeys;

internal sealed unsafe class HotbarView : IDisposable
{
    private readonly IAddonLifecycle lifecycle;
    private readonly IGameGui gui;
    private readonly IPluginLog log;
    private readonly string[] names=Enumerable.Range(0,10).Select(i=>i==0?"_ActionBar":"_ActionBar"+i.ToString("00")).ToArray();
    private readonly SlotTint[] changes=new SlotTint[120];
    private readonly ThunderIcon[] thunder=new ThunderIcon[120];
    private bool restorePending;
    private long restoreBy;
    private bool iconFailed;
    private BarClient.Session? session;
    private bool failed;
    private int generation;
    private long nextReport;
    private int writes,brightened;
    private static readonly AddonEvent[] Events={
        AddonEvent.PostRequestedUpdate,AddonEvent.PostUpdate,AddonEvent.PreDraw,AddonEvent.PreFinalize
    };

    public HotbarView(IAddonLifecycle lifecycle,IGameGui gui,IPluginLog log)
    {
        this.lifecycle=lifecycle;this.gui=gui;this.log=log;
        foreach(var kind in Events)lifecycle.RegisterListener(kind,names,OnEvent);
    }

    internal void Update(BarClient.Session? active)
    {
        if(active==null)failed=false;
        if(failed)return;
        if(ReferenceEquals(session,active))
        {
            if(active==null && restorePending)Restore();
            return;
        }
        if(session!=null)Restore();
        session=active;
        if(active==null)return;
        iconFailed=false;
        restorePending=false;
        Array.Clear(reported);
        nextReport=0;
        writes=brightened=0;
        log.Information($"V1434 view start generation={++generation} count={active.Tints?.Count}");
    }

    private void OnEvent(AddonEvent kind,AddonArgs args)
    {
        if(kind==AddonEvent.PreFinalize)
        {
            int closing=Array.IndexOf(names,args.AddonName);
            if(closing>=0){Array.Clear(changes,closing*12,12);Array.Clear(thunder,closing*12,12);}
            return;
        }
        if(session==null || failed)return;
        try
        {
            int index=Array.IndexOf(names,args.AddonName);
            if(index<0)return;
            // Do not alternate native and simulated tints between update and draw.
            // Keep the override until the bridge pauses, the slot changes or the session ends.
            var data=session.Tints;
            if(data!=null)Apply(index,args.GetAddonPointer<AddonActionBarBase>(),data,kind==AddonEvent.PreDraw);
        }
        catch(Exception ex)
        {
            failed=true;
            log.Error(ex,"V1434 技能栏亮暗同步暂停，保留按键转发。");
            Restore();
        }
    }

    private static Tint Read(AtkComponentIcon* icon)
    {
        var image=icon->IconImage;
        return new Tint((icon->Flags&IconComponentFlags.IsDisabled)!=0,
            image->MultiplyRed,image->MultiplyGreen,image->MultiplyBlue);
    }
    private static void Paint(AtkComponentIcon* icon,Tint before,Tint after)
    {
        if(before.Disabled!=after.Disabled)icon->SetIconImageDisableState(after.Disabled);
        var image=icon->IconImage;
        if(image==null)return;
        // Some HUD refreshes restore the gray image without changing IsDisabled.
        // Never adjust parent, cooldown, combo, count or collision nodes.
        image->MultiplyRed=after.R;
        image->MultiplyGreen=after.G;
        image->MultiplyBlue=after.B;
        image->IsDirty=true;
    }

    // Only replace the visible component. No writes to the hotbar command, recast,
    // key binding, icon sheet or saved HUD. Keep no native pointers across frames.
    private struct ThunderIcon
    {
        public uint Native;
        public uint Action;
        public bool Owned=>Native!=0;
        public static uint Replacement(uint action,uint native)=> (action,native) switch
        {
            (144 or 153 or 36986,2673)=>459,
            (7447 or 7420 or 36987,2674)=>2662,
            _=>0
        };
    }

    private void SyncIcon(int index,int slot,uint id,AtkComponentIcon* icon,bool enabled)
    {
        ref var saved=ref thunder[index*12+slot];
        uint current=icon->IconId;
        if(saved.Owned && (id!=saved.Action || current!=ThunderIcon.Replacement(id,saved.Native)))
            saved=default;
        if(!enabled && !saved.Owned)return;
        if(enabled && (saved.Owned || iconFailed))return;
        uint desired=enabled?ThunderIcon.Replacement(id,current):saved.Native;
        if(desired==0)
        {
            if(enabled && !reported[index*12+slot])
            {
                log.Information($"V1501 thunder {names[index]}[{slot+1}] action={id} icon={current} unchanged");
                reported[index*12+slot]=true;
            }
            return;
        }
        try
        {
            icon->LoadIcon(desired);
            if(enabled)saved=new ThunderIcon{Action=id,Native=current};
            else saved=default;
            if(icon->IconId!=desired && (icon->Flags&IconComponentFlags.IsIconLoading)==0)
                iconFailed=true;
            if(!enabled || !reported[index*12+slot] || iconFailed)
                log.Information($"V1501 thunder {names[index]}[{slot+1}] action={id} icon={current}->{desired} read={icon->IconId} active={enabled}");
            reported[index*12+slot]=enabled;
        }
        catch(Exception ex)
        {
            if(!enabled)saved=default;
            iconFailed=true;
            log.Warning(ex,"V1501 雷系图标同步暂停，保留亮暗、冷却与按键转发。");
        }
    }
    private readonly bool[] reported=new bool[120];

    private void Apply(int index,AddonActionBarBase* bar,Dictionary<uint,bool>? data,bool drawing)
    {
        if(bar==null || bar->IsCrossHotbar || bar->RaptureHotbarId>=10 || bar->DragDropInProgress)return;
        var ui=UIModule.Instance();
        if(ui==null)return;
        var bars=ui->GetRaptureHotbarModule();
        if(bars==null)return;
        int count=Math.Min(12,Math.Min((int)bar->SlotCount,bar->ActionBarSlotVector.Count));
        long now=Environment.TickCount64;
        bool report=index==0 && drawing && now>=nextReport;
        int seen=0,readyCount=0,light=0;
        string sample="";
        for(int i=0;i<count;i++)
        {
            ref var prior=ref changes[index*12+i];
            ref var picture=ref thunder[index*12+i];
            if(!prior.Owned && !picture.Owned && data==null)continue;
            var slot=bars->GetSlotById(bar->RaptureHotbarId,(uint)i);
            if(slot==null || slot->CommandType!=RaptureHotbarModule.HotbarSlotType.Action)
            { prior=default;picture=default;continue; }
            var id=slot->CommandId;
            bool? ready=data!=null && data.TryGetValue(id,out bool available)?available:null;
            if(!ready.HasValue && !prior.Owned && !picture.Owned)continue;
            if(picture.Owned && picture.Action!=id)picture=default;
            ref var visual=ref bar->ActionBarSlotVector[i];
            var drag=visual.ComponentDragDrop;
            var icon=drag==null?null:drag->AtkComponentIcon;
            if(icon==null && visual.Icon!=null)icon=visual.Icon->GetAsAtkComponentIcon();
            if(icon==null || icon->IconImage==null || icon->IconId==0 ||
                (icon->Flags&(IconComponentFlags.IsBeingDragged|IconComponentFlags.IsIconLoading))!=0)continue;
            if(ready.HasValue && ProcDash.IsThunder(id))
            {
                SyncIcon(index,i,id,icon,true);
                if(icon->IconImage==null)continue;
            }
            var before=Read(icon);
            if(prior.Decide(id,icon->IconId,before,ready,out var after))
            {
                Paint(icon,before,after);
                writes++;
                if(ready==true)brightened++;
            }
            if(!ready.HasValue && picture.Owned)SyncIcon(index,i,id,icon,false);
            if(!report || !ready.HasValue || icon->IconImage==null)continue;
            seen++;
            var result=Read(icon);
            if(ready.Value)
            {
                readyCount++;
                if(!result.Disabled && result.R>50)light++;
                if(sample=="" || id==152)
                {
                    var img=icon->IconImage;
                    sample=$"id={id} dim={before.Disabled}->{result.Disabled} rgb={before.R}->{result.R} inherited={img->MultiplyRed_2} alpha={img->Alpha_2} parent={(img->ParentNode==null?0:img->ParentNode->MultiplyRed)}";
                }
            }
        }
        if(!report)return;
        nextReport=now+2500;
        log.Information($"V1434 view gen={generation} slots={seen} expected={readyCount} bright={light} writes={writes} lighten={brightened} {sample}");
        writes=brightened=0;
        try
        {
            // Read-only comparison, never change native cast, queue or action sequences.
            var manager=Manager.Instance();
            if(manager!=null)
                log.Information($"V1434 native cast={manager->CastActionId} lock={manager->AnimationLock:F2} queued={manager->ActionQueued} seq={manager->LastUsedActionSequence}/{manager->LastHandledActionSequence} status152={manager->GetActionStatus(ActionType.Action,152,0xE0000000,false,false)} status7561={manager->GetActionStatus(ActionType.Action,7561,0xE0000000,false,false)}");
        }
        catch(Exception e){log.Warning(e,"V1434 无法读取原生动作状态");}
    }

    private void Restore()
    {
        bool ending=session!=null;
        if(ending)restoreBy=Environment.TickCount64+3000;
        session=null;
        for(int i=0;i<names.Length;i++)
        {
            bool owned=false;
            for(int n=0;n<12;n++)owned|=changes[i*12+n].Owned || thunder[i*12+n].Owned;
            if(!owned)continue;
            try{Apply(i,gui.GetAddonByName<AddonActionBarBase>(names[i],1),null,false);}
            catch(Exception e){log.Warning(e,"技能栏刷新失败");}
        }
        restorePending=Environment.TickCount64<restoreBy && Array.Exists(thunder,item=>item.Owned);
        if(!restorePending){Array.Clear(changes);Array.Clear(thunder);}
        if(ending)log.Information($"V1434 view end generation={generation}");
    }

    public void Dispose()
    {
        foreach(var kind in Events)lifecycle.UnregisterListener(kind,names,OnEvent);
        if(session!=null || restorePending)Restore();
    }
}
