namespace EnochianKeys;

// Only ordinary bright / dim icon values get normalized. Keep a separate copy of
// the incoming tint for each slot so a refresh cannot become the new baseline.
internal readonly record struct Tint(bool Disabled, byte R, byte G, byte B)
{
    internal bool Plain => R==G && G==B && (R==50 || R==100);
    internal Tint For(bool dim)
    {
        byte value=dim?(byte)50:(byte)100;
        return Plain ? new Tint(dim,value,value,value) : this with { Disabled=dim };
    }
}
internal struct SlotTint
{
    private uint action,icon;
    private Tint original,applied;
    internal bool Owned => action!=0;

    internal bool Decide(uint id,uint iconId,Tint current,bool? ready,out Tint next)
    {
        if(action!=id || icon!=iconId || current!=applied)this=default;
        next=current;
        if(!ready.HasValue || id==0 || iconId==0)
        {
            if(Owned)next=original;
            this=default;
            return current!=next;
        }
        next=current.For(!ready.Value);
        if(next==current)return false;
        if(!Owned){original=current;action=id;icon=iconId;}
        applied=next;
        if(next==original)this=default;
        return true;
    }
}
