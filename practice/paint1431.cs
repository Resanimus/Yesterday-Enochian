using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
class PaintCheck {
    const BindingFlags B=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h,out uint color,out byte alpha,out uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int idx);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc,int x,int y);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static int Main(string[] args) {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        var dll=typeof(SimScheduler).Assembly;
        var spec=dll.GetType("Simulant.Content.Training.EwVirtualTrial",true);
        var model=spec.GetMethod("CreateModel",B).Invoke(Activator.CreateInstance(spec),null);
        var v=model.GetType().GetField("Virtual",B).GetValue(model);
        var type=dll.GetType("Simulant.UI.EwVirtualBar",true);
        var rect=Screen.PrimaryScreen.WorkingArea;
        using(var w=(Form)Activator.CreateInstance(type,B,null,new object[]{model,new Rectangle(18,18,356,259),null},null)){
            var frame=type.BaseType.GetMethod("Present",B);
            if(args.Length>0 && args[0]=="opacity")w.Opacity=.995;
            int paints=0,pass=0;
            w.Paint+=delegate{paints++;};
            int step=0;
            foreach(bool edit in new[]{false,true,false,false}){
                if(step==3)type.BaseType.GetMethod("SuspendHud",B).Invoke(w,null);
                var before=paints;
                if(!edit)v.GetType().GetField("Starts",B).SetValue(v,step+1);
                for(int i=0;i<4;i++){
                    frame.Invoke(w,new object[]{rect,edit,0d});
                    Application.DoEvents();Thread.Sleep(25);
                }
                uint c,flags;byte a;
                var configured=GetLayeredWindowAttributes(w.Handle,out c,out a,out flags);
                var ex=GetWindowLong(w.Handle,-20);
                var pt=w.PointToScreen(new Point(2,4));
                bool hit=WindowFromPoint(pt)==w.Handle;
                bool color=false;
                if(hit){
                    var screen=GetDC(IntPtr.Zero);
                    var pixel=GetPixel(screen,pt.X,pt.Y);
                    ReleaseDC(IntPtr.Zero,screen);
                    color=Math.Abs((int)(pixel&255)-28)<=5 && Math.Abs((int)((pixel>>8)&255)-38)<=5 && Math.Abs((int)((pixel>>16)&255)-58)<=5;
                }
                bool drawn=edit||(int)type.GetField("painted",B).GetValue(w)==step+1;
                Console.WriteLine("step={0} edit={1} hit={2} style={3:X} configured={4} alpha={5} paints={6} completed={7} headerColor={8}",step,edit,hit,ex,configured,a,paints-before,drawn,color);
                if(hit && paints>before && drawn && color && ((ex&0x80000)==0 || (configured && a>0)))pass++;
                step++;
            }
            Console.WriteLine("Real window checks {0}/4",pass);
            return pass==4?0:1;
        }
    }
}
