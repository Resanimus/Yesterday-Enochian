using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace EnochianKeys;
public sealed class Plugin : IDalamudPlugin
{
    private readonly IFramework framework;
    private readonly IClientState client;
    private readonly IPlayerState player;
    private readonly IGameGui gui;
    private readonly IKeyState keys;
    private readonly IPluginLog log;
    private readonly BarClient bridge;
    private readonly HotbarView view;
    private readonly IDalamudPluginInterface plugin;
    private readonly ThunderFrames frames;
    private readonly InputId[] slots=new InputId[120];
    private bool sharpHeld;
    private bool failed;
    private readonly bool[] held=new bool[120];
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window,out uint pid);

    public Plugin(IFramework framework,IClientState client,IPlayerState player,IGameGui gui,IKeyState keys,IPluginLog log,IAddonLifecycle lifecycle,IDalamudPluginInterface plugin)
    {
        this.framework=framework;this.client=client;this.player=player;this.gui=gui;this.keys=keys;this.log=log;
        for(int i=0;i<120;i++)slots[i]=Enum.Parse<InputId>($"HOTBAR_{i/12+1}_{"1234567890AB"[i%12]}");
        bridge=new BarClient(e=>log.Error(e,"热键栏连接异常"));
        view=new HotbarView(lifecycle,gui,log);
        this.plugin=plugin;
        frames=new ThunderFrames(gui,log);
        plugin.UiBuilder.Draw+=DrawFrames;
        framework.Update+=OnFrame;
    }
    private void DrawFrames()=>frames.Draw(!failed && bridge.Current?.Thundercloud==true &&
        client.IsLoggedIn && player.ClassJob.RowId==25 && !gui.GameUiHidden);
    private bool Down(int key)=>keys.IsVirtualKeyValid(key)&&keys[key];
    private unsafe void OnFrame(IFramework _)
    {
        var s=bridge.Current;
        view.Update(!failed && s?.Tints!=null && client.IsLoggedIn && player.ClassJob.RowId==25 && !gui.GameUiHidden ? s : null);
        if(s==null || failed) return;
        try
        {
            GetWindowThreadProcessId(GetForegroundWindow(),out var pid);
            if(pid!=Environment.ProcessId||!client.IsLoggedIn||player.ClassJob.RowId!=25||gui.GameUiHidden)return;
            var ui=UIModule.Instance();
            if(ui==null)return;
            var atk=ui->GetRaptureAtkModule();
            if(atk==null||atk->IsTextInputActive()||Dalamud.Bindings.ImGui.ImGui.GetIO().WantTextInput)return;
            var input=ui->GetUIInputData();
            var bars=ui->GetRaptureHotbarModule();
            if(input==null||bars==null)return;
            int mods=(Down(18)||Down(164)||Down(165)?1:0)|(Down(17)||Down(162)||Down(163)?2:0)|(Down(16)||Down(160)||Down(161)?4:0);
            if((mods&3)==3)return;
            bool down=s.Key!=0 && Down(s.Key);
            bool sharp=down && mods==s.Mods;
            bool triggerSharp=sharp && !sharpHeld;
            if(triggerSharp)s.Outbox.Writer.TryWrite((3574,-1,Stopwatch.GetTimestamp()));
            sharpHeld=down;
            if(sharp && s.Exclusive) keys[s.Key]=false;
            for(int i=0;i<slots.Length;i++)
            {
                bool pressed=input->IsInputIdPressed(slots[i]);
                if(!pressed){held[i]=false;continue;}
                if(held[i])continue;
                held[i]=true;
                if(triggerSharp)continue;
                int bar=i/12;
                if(bar==0)
                {
                    var main=gui.GetAddonByName<AddonActionBar>("_ActionBar",1);
                    if(main!=null)bar=main->RaptureHotbarId;
                }
                if(bar>=10)continue;
                var slot=bars->GetSlotById((uint)bar,(uint)(i%12));
                if(slot==null || slot->CommandType!=RaptureHotbarModule.HotbarSlotType.Action)continue;
                s.Outbox.Writer.TryWrite(((int)slot->CommandId,i,Stopwatch.GetTimestamp()));
            }
        }
        catch(Exception e){failed=true;bridge.Dispose();log.Error(e,"热键栏读取已暂停，请重新加载昨日天语桥接。");}
    }
    public void Dispose()
    {
        plugin.UiBuilder.Draw-=DrawFrames;
        framework.Update-=OnFrame;view.Dispose();if(!failed)bridge.Dispose();
    }
}
