// Stand-ins for a single twelve-slot HUD. No game process, game assembly or game data.
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System.Numerics;
namespace FFXIVClientStructs.FFXIV.Common.Math {
    struct Bounds { public Vector2 Size; }
}
namespace Dalamud.Bindings.ImGui {
    class ImGui {
        public Vector2 Pos=>new(100,200);
        public static readonly List<Vector2> Lines=new();
        public static ImGui GetMainViewport()=>new();
        public static ImGui GetBackgroundDrawList()=>new();
        public void AddLine(Vector2 a,Vector2 b,uint col,float width){Lines.Add(a);Lines.Add(b);}
    }
}
namespace EnochianKeys {class BarClient {public class Session {public Dictionary<uint,bool>? Tints;}}}
namespace Dalamud.Game.Addon.Lifecycle {
    enum AddonEvent {PreFinalize,PostRequestedUpdate,PostUpdate,PreDraw}
}
namespace Dalamud.Game.Addon.Lifecycle.AddonArgTypes {
    unsafe class AddonArgs {
        public required string AddonName;
        public nint Bar;
        public T* GetAddonPointer<T>() where T:unmanaged =>(T*)Bar;
    }
}
namespace Dalamud.Plugin.Services {
    class IAddonLifecycle {
        readonly Dictionary<AddonEvent,Action<AddonEvent,AddonArgs>> handlers=new();
        public void RegisterListener(AddonEvent e,string[] names,Action<AddonEvent,AddonArgs> f)=>handlers.Add(e,f);
        public void UnregisterListener(AddonEvent e,string[] names,Action<AddonEvent,AddonArgs> f)=>handlers.Remove(e);
        public void Frame(AddonEvent e,AddonArgs a)=>handlers[e](e,a);
        public int Count=>handlers.Count;
    }
    unsafe class IGameGui {
        public nint Bar;
        public T* GetAddonByName<T>(string name,int i)where T:unmanaged=>name=="_ActionBar"?(T*)Bar:null;
    }
    class IPluginLog {
        public void Information(string s){if(s.Contains("gen=1 "))Console.WriteLine(s);}
        public void Error(Exception e,string s)=>throw new Exception(s,e);
        public void Warning(Exception e,string s)=>throw new Exception(s,e);
    }
}
namespace FFXIVClientStructs.FFXIV.Client.Game {
    enum ActionType {Action}
    unsafe struct ActionManager {
        public static ActionManager* Instance()=>null;
        public uint CastActionId,LastUsedActionSequence,LastHandledActionSequence;
        public float AnimationLock;public bool ActionQueued;
        public uint GetActionStatus(ActionType type,uint id,uint target,bool a,bool b)=>0;
    }
}
namespace FFXIVClientStructs.FFXIV.Client.UI.Misc {
    unsafe struct RaptureHotbarModule {
        public enum HotbarSlotType{Action,Macro}
        public struct Slot{public HotbarSlotType CommandType;public uint CommandId;}
        public Slot* Slots;
        public Slot* GetSlotById(uint bar,uint i)=>Slots+i;
    }
}
namespace FFXIVClientStructs.FFXIV.Client.UI {
    unsafe struct UIModule {
        public RaptureHotbarModule* Bars;
        public static UIModule* Self;
        public static UIModule* Instance()=>Self;
        public RaptureHotbarModule* GetRaptureHotbarModule()=>Bars;
    }
    unsafe struct AddonActionBarBase {
        public bool IsVisible;public float Scale;
        public bool IsCrossHotbar,DragDropInProgress;public byte SlotCount,RaptureHotbarId;
        public Buffer ActionBarSlotVector;
        public struct Buffer{ public int Count; public Visual* Slots; public ref Visual this[int i]=>ref Slots[i]; }
        public struct Visual {public Drag* ComponentDragDrop; public Node* Icon;}
        public struct Drag {public AtkComponentIcon* AtkComponentIcon;}
        public struct Node {public AtkComponentIcon* GetAsAtkComponentIcon()=>null;}
    }
}
namespace FFXIVClientStructs.FFXIV.Component.GUI {
    [Flags]enum IconComponentFlags {IsDisabled=1,IsIconLoading=2,IsBeingDragged=4}
    unsafe struct Image {
        public bool Hidden;
        public bool IsVisible()=>!Hidden;
        public float ScreenX,ScreenY,Width,Height;
        public Vector2 Size;
        public void GetBounds(FFXIVClientStructs.FFXIV.Common.Math.Bounds* target)=>target->Size=Size;
        public byte MultiplyRed,MultiplyGreen,MultiplyBlue,MultiplyRed_2,Alpha_2;
        public Image* ParentNode;
        public bool IsDirty;
    }
    unsafe struct AtkComponentIcon {
        public Image* IconImage;
        public uint IconId;
        public int Loads;
        public bool LoadIcon(uint id){IconId=id;Loads++;return true;}
        public IconComponentFlags Flags;
        public void SetIconImageDisableState(bool d){
            if(d)Flags|=IconComponentFlags.IsDisabled;else Flags&=~IconComponentFlags.IsDisabled;
            IconImage->MultiplyRed=IconImage->MultiplyGreen=IconImage->MultiplyBlue=d?(byte)50:(byte)100;
        }
    }
}
