using System.Numerics;
namespace EnochianKeys;

internal static class ProcDash
{
    internal static bool IsThunder(uint id)=>id is 153 or 144 or 36986 or 7420 or 7447 or 36987;
    internal static float Phase(double seconds)=>(float)(seconds*4.74%1);
    // Coordinates in screen space. Decreasing t moves left along the upper edge.
    internal static Vector2 Point(int edge,float t)=>edge switch
    {
        0=>new(t,0), 1=>new(0,1-t), 2=>new(1-t,1), _=>new(1,t)
    };
    internal static bool Segment(int index,float phase,out float a,out float b)
    {
        float p=(index-phase)/5;
        a=Math.Max(0,p);
        b=Math.Min(1,p+.104f);
        return b>a;
    }
}
