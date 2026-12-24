using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using System.Diagnostics;
using Simulant.Simulation;
using Simulant.Simulation.Timeline;
using Simulant.UI;

class ProbeTest
{
    const BindingFlags B = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static Assembly dll = typeof(SimScheduler).Assembly;
    static Type spec=dll.GetType("Simulant.Content.Training.EwVirtualTrial",true);
    static Type bar=dll.GetType("Simulant.UI.EwVirtualBar",true);
    static Type layout=bar.BaseType;
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    static object Run(object obj,string method,params object[] args){return obj.GetType().GetMethod(method,B).Invoke(obj,args);}
    static object Field(object obj,string n){return obj.GetType().GetField(n,B).GetValue(obj);}
    static void Put(object obj,string n,object data){obj.GetType().GetField(n,B).SetValue(obj,data);}
    static object Prop(object obj,string n){return obj.GetType().GetProperty(n,B).GetValue(obj,null);}
    static object Fresh(){var preset=Activator.CreateInstance(spec);spec.GetProperty("FireStart",B).SetValue(preset,true,null);spec.GetProperty("UseBridge",B).SetValue(preset,false,null);spec.GetProperty("RandomProcs",B).SetValue(preset,false,null);return Run(preset,"CreateModel");}
    static int checks;
    static void Check(bool condition,string msg){if(!condition)throw new Exception(msg);checks++;}
    static void Shot(Control c,string name){
        using(var b=new Bitmap(c.Width,c.Height)){c.DrawToBitmap(b,c.ClientRectangle);b.Save(name+".png");}
    }
    static void Stats(string title,List<double> samples){
        var a=samples.OrderBy(x=>x).ToArray();
        Console.WriteLine("{0} n={1} p50={2:F3} p95={3:F3} max={4:F3} ms",title,a.Length,a[(a.Length-1)/2],a[(int)Math.Ceiling(a.Length*.95)-1],a.Last());
    }
    static void Press(object v,uint id,double now){Run(v,"Press",id,now,now,Vector2.Zero,"test",0);}
    static void Tick(object v,double now){Run(v,"Step",now,Vector2.Zero,true);}
    static void GUI(){
        using(var form=new Form{ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-23000,-23000),ClientSize=new Size(942,425)})
        using(var control=new PresetControl{Dock=DockStyle.Fill}){
            form.Controls.Add(control);form.Show();
            var ui=(SimPresetBase)Activator.CreateInstance(spec);
            Run(control,"LoadPreset",ui); Application.DoEvents();
            Check(ui.Level==90 && ui.TerritoryId==1083 && ui.Options.Count==21,"preset");
            Check(control.Controls.Find("btnRetry",true).Single().Text=="重置木桩","reset");
            Check(!control.Controls.Find("ewProfile",true).Any(),"isolated");
            var preset=Activator.CreateInstance(spec);
            foreach(var o in ui.Options)Run(o,"ApplyTo",preset,new Random());
            var state=Run(preset,"CreateModel");
            Check((bool)Prop(preset,"Motion") && (bool)Prop(preset,"HoldLoop") && (bool)Prop(preset,"Effects") && (double)Prop(preset,"Transition")==.6 && !(bool)Prop(preset,"ExtraFireMotion") && !(bool)Prop(preset,"Circle"),"visual defaults");
            var v=Field(state,"Virtual");
            Check((bool)Field(v,"NativeDisplay") && (bool)Field(v,"SwapIV") && (bool)Field(v,"SwapArea") && (bool)Field(v,"Bridge") && !(bool)Field(v,"Exclusive") && !(bool)Prop(v,"FirePrepared") && (double)Field(state,"BaseGcd")==2.42 && ((string[])Field(v,"Bindings"))[2]=="Ctrl+F7","options");
            Shot(control,"options143");
            Check(!(bool)Field(v,"InstantDespair"),"training off");
            spec.GetProperty("InstantDespair",B).SetValue(preset,true,null);
            Check((bool)Field(Field(Run(preset,"CreateModel"),"Virtual"),"InstantDespair"),"training on");
            var phase=dll.GetType("Simulant.Content.U7a.Presets.P5黑魔658",true);
            var p5=(SimPresetBase)Activator.CreateInstance(phase);
            Run(control,"LoadPreset",p5);Application.DoEvents();
            Shot(control,"p5Options");
            Check(p5.Level==100 && p5.TerritoryId==1238 && p5.Options.Count==13,"p5 preset");
            var run=(SimPresetBase)Activator.CreateInstance(phase);
            typeof(SimPresetBase).GetProperty("Random",B).SetValue(run,new Random(13),null);
            foreach(var o in p5.Options)Run(o,"ApplyTo",run,new Random(13));
            Check(Prop(run,"PlayerSlot").ToString()=="D4" && (bool)Prop(run,"ClearEnding"),"D4 and clear");
            var pack=Run(run,"Pack");
            Check((string)Prop(pack,"Version")=="6.58" && (int)Prop(pack,"RulesLevel")==90,"90 rules inside 100");
            var state5=Run(pack,"CreateModel");
            var v5=Field(state5,"Virtual");
            Check(!(bool)Field(v5,"InstantDespair") && !(bool)Prop(v5,"FirePrepared") && (bool)Field(v5,"Bridge"),"p5 defaults");
            phase.GetProperty("InstantDespair",B).SetValue(run,true,null);
            var armed=Run(Run(run,"Pack"),"CreateModel");
            var va=Field(armed,"Virtual");
            Press(va,152,0);Tick(va,3.5);Press(va,16505,3.6);
            Check((int)Field(armed,"Mp")==0 && (double)Field(armed,"CastLength")==0,"p5 BLM Fire III to instant Despair");
            Check((int)Field(state5,"Mp")==10000 && !(bool)Field(v5,"InstantDespair"),"independent state");
            var host=dll.GetType("Simulant.HistoricalJobs.HistoricalJobHost",true);
            var mode=dll.GetType("Simulant.HistoricalJobs.EncounterHealth",true);
            var damage=host.GetMethod("DamageToApply",B);
            Check((uint)damage.Invoke(null,new object[]{Enum.Parse(mode,"TrainingDummy"),777u})==777,"training damage");
            Check((uint)damage.Invoke(null,new object[]{Enum.Parse(mode,"Scripted"),777u})==0,"health isolation");
            Check(phase.GetMethod("BuildExercise",B).DeclaringType==phase.BaseType,"use existing P5 timeline");
            form.Close();
        }
        foreach(string k in new[]{"Ctrl+F5","F8","SHIFT+F10","Ctrl+Shift+9","alt+Q","Ctrl+Alt+F5","w","","Ctrl+C","F12","Alt+F4","Shift+e"}){
            bool ok=(bool)bar.GetMethod("Parse",B).Invoke(null,new object[]{k,0u,0u});
            Check(ok==new[]{"Ctrl+F5","F8","SHIFT+F10","Ctrl+Shift+9","alt+Q"}.Contains(k),"key "+k);
        }
    }
    static void Bench(bool precise){
        var m=Fresh();var v=Field(m,"Virtual");
        var off=new Rectangle(-16000,-16000,1920,1080);
        using(var window=(Form)Activator.CreateInstance(bar,B,null,new object[]{m,null,null},null))
        using(var lease=(IDisposable)Activator.CreateInstance(dll.GetType("Simulant.Content.Training.TrialPrecision",true)))
        using(var scheduler=new SimScheduler((ex,where)=>Console.WriteLine(ex)))
        using(var done=new ManualResetEventSlim(false)){
            var frame=layout.GetMethod("Present",B);
            Action<bool,double> present=(edit,t)=>frame.Invoke(window,new object[]{off,edit,t});
            Put(v,"Bindings",new string[]{"Ctrl+Shift+F9","","",""});
            present(false,0);Application.DoEvents();
            var keys=(bool[])Field(window,"registered");
            Check(keys[0]&&!keys[1],"hotkey registered");
            present(true,0);Check(!keys[0],"edit releases");
            present(false,0);Check(keys[0],"edit rebind");
            layout.GetMethod("SuspendHud",B).Invoke(window,null);Check(!keys[0],"suspend releases");
            present(false,0);Check(keys[0],"rebind");
            scheduler.Start();
            var input=new List<double>();var handoff=new List<double>();
            double begin=0;int idx=0;object test=null;
            Action<uint,string,int> post=(id,source,age)=>{
                var received=scheduler.ElapsedSeconds;
                scheduler.ScheduleAfter(0,()=>{
                    var t=scheduler.ElapsedSeconds;
                    Run(test,"Press",id,received,t,Vector2.Zero,source,0);
                    if(idx>=10){
                        input.Add((scheduler.ElapsedSeconds-begin)*1000);
                        handoff.Add((t-received)*1000);
                    }
                    done.Set();
                });
            };
            Put(v,"Submit",post);
            for(idx=0;idx<260;idx++){
                test=Field(Fresh(),"Virtual");done.Reset();
                begin=scheduler.ElapsedSeconds;
                Check(PostMessage(window.Handle,0x312,(IntPtr)200,IntPtr.Zero),"post");
                Application.DoEvents();
                Check(done.Wait(900),"dispatch");
                Check((uint)Field(test,"LastId")==3574,"actual key");
            }
            Stats("Synthetic WM_HOTKEY post to local action end",input);Stats("Scheduler handoff",handoff);
            layout.GetMethod("SuspendHud",B).Invoke(window,null);
            Check(!keys[0],"unregistered");
            Put(v,"Bindings",new string[]{"","","",""});
            present(false,0);
            var clicked=new List<uint>();
            Put(v,"Submit",(Action<uint,string,int>)((id,src,age)=>clicked.Add(id)));
            for(int i=0;i<32;i++){
                int xy=((window.Height*(64+74*(i/8))/376)<<16)+(window.Width*(38+63*(i%8))/516);
                PostMessage(window.Handle,0x201,(IntPtr)1,(IntPtr)xy);
                PostMessage(window.Handle,0x202,IntPtr.Zero,(IntPtr)xy);
                Application.DoEvents();
            }
            Check(clicked.SequenceEqual((uint[])v.GetType().GetField("Slots",B).GetValue(null)),"clicks");
            present(true,0);
            PostMessage(window.Handle,0x201,(IntPtr)1,(IntPtr)((54<<16)+45));
            PostMessage(window.Handle,0x202,IntPtr.Zero,(IntPtr)((54<<16)+45));
            Application.DoEvents();Check(clicked.Count==32,"layout does not cast");
            present(false,0);
            Press(v,3574,0);Press(v,153,.26);present(false,.34);Shot(window,"queued143");
            Tick(v,.66);Tick(v,2.6);present(false,2.8);Shot(window,"ready143");
            Press(v,3577,2.80);Tick(v,3.14);Tick(v,5.6);present(false,5.6);Shot(window,"result143");
            Check((int)Field(m,"Mp")==8000 && (int)Field(v,"Resolved")==3 && (bool)Prop(m,"ThunderProc"),"combo");
            Run(lease,"Set",precise);
            Check((bool)Field(lease,"held")==precise,"timer request");
            var samples=new List<double>();var postcast=new List<double>();
            done.Reset();
            for(int j=0;j<64;j++){
                var run=Field(Fresh(),"Virtual");
                scheduler.ScheduleAfter(.009*j,()=>{
                    var start=scheduler.ElapsedSeconds;
                    Press(run,3574,start);
                    scheduler.Schedule(start+.32,()=>Press(run,153,scheduler.ElapsedSeconds));
                    scheduler.Schedule(start+.66,()=>{
                        var at=scheduler.ElapsedSeconds;
                        Tick(run,at);
                        if((int)Field(run,"Fired")==1)samples.Add((double)Field(run,"LateMs"));
                        double next=at+2.42+.06;
                        scheduler.Schedule(next-.25,()=>Press(run,3577,scheduler.ElapsedSeconds));
                        scheduler.Schedule(next,()=>{
                            Tick(run,scheduler.ElapsedSeconds);
                            if((int)Field(run,"Fired")==2)postcast.Add((double)Field(run,"LateMs"));
                            if(postcast.Count==64)done.Set();
                        });
                    });
                });
            }
            Check(done.Wait(6500)&&samples.Count==64&&postcast.Count==64,"real queue firing");
            Stats("Sharp -> Thunder lateness",samples);
            Stats("Thunder -> Fire4 lateness",postcast);
            lease.Dispose();
            Check(!(bool)Field(lease,"held"),"timer release");
        }
    }
    static void Extras(object data){
        var m=Fresh();var v=Field(m,"Virtual");
        var rect=new Rectangle(-16000,-16000,1920,1080);
        Func<string,Form> make=name=>(Form)Activator.CreateInstance(dll.GetType("Simulant.UI."+name,true),B,null,new object[]{m,null,null},null);
        using(var saved=(Form)Activator.CreateInstance(dll.GetType("Simulant.UI.EwTargetForm",true),B,null,new object[]{m,new Rectangle(156,78,378,72),null},null)){
            Run(saved,"Present",rect,true,0d);
            Check(saved.Bounds==new Rectangle(rect.X+156,rect.Y+78,180,81),"legacy anchor and scale");
        }
        using(var target=make("EwTargetForm"))
        using(var tick=make("EwTickForm"))
        using(var element=make("EwElementForm"))
        using(var sharp=(Form)Activator.CreateInstance(dll.GetType("Simulant.UI.EwHudPiece",true),B,null,new object[]{3574u,m,null,null},null)){
            Run(sharp,"LoadIcons",data);
            Run(target,"Present",rect,false,0d);
            Check(!target.Visible,"empty status");
            Run(target,"Present",rect,true,0d);
            Check(target.Visible,"preview");
            Check(((Bitmap[])Field(target,"icons")).All(x=>x!=null),"target icons");
            Check(((Bitmap[])Field(target,"icons")).All(x=>x.Height*3==x.Width*4),"native status textures");
            Check(target.Size==new Size(120,54),"native size");
            int clicks=0;
            Put(v,"Submit",(Action<uint,string,int>)((id,src,age)=>{if(id==3574 && src=="floating") clicks++;}));
            Run(sharp,"Present",rect,true,0d);
            Run(sharp,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,25,25,0));
            Check(clicks==0,"no Sharp in edit mode");
            Run(sharp,"Present",rect,false,0d);
            Run(sharp,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,25,25,0));
            Check(clicks==1,"floating sharp");
            Press(v,3574,0);Press(v,153,.26);Tick(v,.66);Tick(v,2.6);Tick(v,3.14);
            Press(v,7560,3.16);Tick(v,3.85);Press(v,25880,3.9);Tick(v,6.6);
            foreach(var w in new[]{target,tick,element,sharp}){
                Run(w,"Present",rect,false,6.7d);
                Check(w.Visible,w.GetType().Name+" live");
                Shot(w,w.GetType().Name+"144");
                Run(w,"Present",rect,true,6.7d);
                Run(w,"OnMouseDown",new MouseEventArgs(MouseButtons.Middle,1,10,10,0));
                Run(w,"Present",rect,false,6.7d);
                Check(!w.Visible,"independent hide");
                Run(w,"Present",rect,true,6.7d);
                Run(w,"OnMouseDown",new MouseEventArgs(MouseButtons.Middle,1,10,10,0));
                Run(w,"Present",rect,false,6.7d);
                Check(w.Visible,"independent show");
            }
            Check(((double[])Field(target,"left")).Count(x=>x>0)==3,"three effects");
            Tick(v,14);Run(target,"Present",rect,false,14d);
            Shot(target,"targetTwo");
            Tick(v,34);Run(target,"Present",rect,false,34d);
            Shot(target,"targetOne");
            using(var b=new Bitmap(target.Width,target.Height)){
                target.DrawToBitmap(b,target.ClientRectangle);
                Check(b.GetPixel(20,18).ToArgb()!=target.TransparencyKey.ToArgb(),"anchored left");
                Check(b.GetPixel(60,18).ToArgb()==target.TransparencyKey.ToArgb(),"unused slots transparent");
                Check(b.GetPixel(1,50).ToArgb()==target.TransparencyKey.ToArgb(),"transparent timer area");
            }
            Tick(v,45);Run(target,"Present",rect,false,45d);Check(!target.Visible,"status timeout");
        }
    }
    static void Panel(string path){
        using(var data=new Simulant.Game.Data.GameDataService(path)){
            Run(data,"Activate");
            Extras(data);
            var defaults=Activator.CreateInstance(spec);
            foreach(var opt in (System.Collections.IEnumerable)Prop(defaults,"Options"))Run(opt,"ApplyTo",defaults,new Random());
            using(var preview=(Form)Activator.CreateInstance(bar,B,null,new object[]{Run(defaults,"CreateModel"),null,null},null)){
                var rect=new Rectangle(-16000,-16000,1920,1080);
                Run(preview,"Present",rect,false,0d);
                Shot(preview,"panelDefault143");
                foreach(bool hidden in new[]{true,false}){
                    Run(preview,"Present",rect,true,0d);
                    Run(preview,"OnMouseDown",new MouseEventArgs(MouseButtons.Middle,1,48,44,0));
                    Run(preview,"Present",rect,false,0d);
                    Check(preview.Visible!=hidden,"middle button visibility");
                }
            }
            var m=Fresh();var v=Field(m,"Virtual");
            Put(v,"Bindings",new string[]{"","","",""});
            using(var w=(Form)Activator.CreateInstance(bar,B,null,new object[]{m,null,null},null)){
                var frame=layout.GetMethod("Present",B);
                Action<double> show=t=>frame.Invoke(w,new object[]{new Rectangle(-16000,-16000,1920,1080),false,t});
                show(0);
                Check(((Bitmap[])Field(w,"images")).All(b=>b!=null),"images loaded");
                Shot(w,"panel143");Put(v,"Linked",true);Put(v,"Bridge",true);Put(v,"LinkStatus","卫月已连接");
                Press(v,3574,0);Press(v,153,.26);show(.34);Shot(w,"panelQueue143");
                Tick(v,.66);Tick(v,2.6);show(2.8);Shot(w,"panelProc143");
                Press(v,3577,2.80);Tick(v,3.14);Tick(v,5.6);show(5.6);Shot(w,"panelFire143");
                for(int width=356;width<=820;width+=35){
                    w.ClientSize=new Size(width,(int)Math.Round(width*376d/516));
                    for(int n=0;n<32;n++)Check((int)Run(w,"Hit",new Point(width*(38+63*(n%8))/516,w.Height*(64+74*(n/8))/376))==n,"scaled hit");
                    Check((int)Run(w,"Hit",new Point(width/2,w.Height-5))==-1,"footer passthrough");
                }
            }
        }
    }
    [STAThread]static int Main(string[] args){
        try {Application.EnableVisualStyles();GUI();Console.WriteLine("Default timer");Bench(false);
            Console.WriteLine("Scoped 1ms timer");Bench(true);
            if(args.Length>0)Panel(args[0]);
            Console.WriteLine("PASS "+checks+" R15.0 UI + queue checks");return 0;}
        catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
