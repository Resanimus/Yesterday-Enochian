using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Reflection;
using Simulant;
using Simulant.Simulation;
using Simulant.UI;

class Demo13
{
    static int count;
    const BindingFlags B=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static void Check(bool result,string name) { if (!result) throw new Exception(name); count++; }
    static void Capture(Control control,string name) {
        Application.DoEvents();
        using(var b=new Bitmap(control.Width,control.Height)) {
            control.DrawToBitmap(b,control.ClientRectangle);
            b.Save(name+".png");
        }
    }
    static Assembly dll=typeof(Configuration).Assembly;
    static SimPresetBase Preset(string name) {
        return (SimPresetBase)Activator.CreateInstance(dll.GetType("Simulant.Content.Training."+name,true));
    }
    [STAThread]static int Main() {
        try {
            Application.EnableVisualStyles();
            var ordinary=Preset("StrikingDummy");
            var preset=Preset("EwPractice");
            Check(ordinary.TerritoryId==1083 && preset.TerritoryId==1083 && preset.Level==90 && ordinary.Level==100,"territories");
            var phases=dll.GetType("Simulant.Core.Environment.PhaseData",true);
            phases.GetMethod("GetPhases",B).Invoke(null,new object[]{1083});
            string oldId=ordinary.GetType().FullName,newId=preset.GetType().FullName;
            var cfg=new Configuration{SelectedPhaseKey=oldId,EwPpsBounds=new Rectangle(85,92,142,32),EwClockBounds=new Rectangle(5,6,357,221)};
            var old=new PresetConfiguration{Id=oldId};
            old.Options.Add(new PresetOptionConfiguration{Name="Endwalker",Value="True"});
            old.Options.Add(new PresetOptionConfiguration{Name="EwGcd",Value="2.37"});
            old.Options.Add(new PresetOptionConfiguration{Name="EwKeyHud",Value="False"});
            old.Options.Add(new PresetOptionConfiguration{Name="SheepCount",Value="9"});
            old.Options.Add(new PresetOptionConfiguration{Name="EwSharpLabel",Value="c2"});
            cfg.Presets.Add(old);
            for(int i=0;i<2;i++){
                object[] path={"sample13.xml"};
                typeof(Configuration).GetMethod("Save",B).Invoke(cfg,path);
                cfg=(Configuration)typeof(Configuration).GetMethod("Load",B).Invoke(null,path);
                Check(cfg.Presets.Count==2&&cfg.SelectedPhaseKey==newId,"upgrade");
                Check(cfg.Presets.Single(o=>o.Id==oldId).Options.Single().Name=="SheepCount","ordinary preserved");
                var v=cfg.Presets.Single(o=>o.Id==newId).Options.ToDictionary(o=>o.Name,o=>o.Value);
                Check(v["EwGcd"]=="2.37"&&v["EwKeyHud"]=="False"&&!v.ContainsKey("EwSharpLabel") && !v.ContainsKey("EwThunderLabel") && !v.ContainsKey("EwThunder4Label")&&v["EwClock"]=="True"&&v["EwPpsHud"]=="False","options");
                Check(cfg.EwPpsBounds.Value.X==85&&cfg.EwClockBounds.Value.Y==6,"bounds");
            }
            typeof(Configuration).GetMethod("ClearEwLayout",B).Invoke(cfg,null);
            Check(!cfg.EwPpsBounds.HasValue&&!cfg.EwClockBounds.HasValue&&cfg.Presets.Count==2,"clear positions only");
            using(var host=new Form{StartPosition=FormStartPosition.Manual,Location=new Point(-18000,-18000),ClientSize=new Size(980,345),ShowInTaskbar=false})
            using(var ui=new PresetControl{Dock=DockStyle.Fill}) {
                host.Controls.Add(ui);
                host.Show();
                Action<SimPresetBase> load=x=>typeof(PresetControl).GetMethod("LoadPreset",B).Invoke(ui,new object[]{x});
                Func<string,Control> find=name=>ui.Controls.Find(name,true).Single();
                load(preset);
                Application.DoEvents();
                Func<string,Control> control=name=>preset.Options.Single(o=>o.PropertyName==name).Control;
                var mode=(ComboBox)find("ewProfile");
                Check(mode.SelectedIndex==1,"default profile");
                Check(find("btnRetry").Text=="重置木桩","reset button");
                Check(preset.Options.Count(o=>o.Control.Visible)==3,"collapsed");
                Capture(ui,"demo");
                host.ClientSize=new Size(840,300);
                Capture(ui,"small");
                host.ClientSize=new Size(980,345);
                foreach(int i in new[]{0,1,2,0,2,1}){
                    mode.SelectedIndex=i;
                    Check(((CheckBox)control("EwClock")).Checked==(i==2),"clock");
                    Check(((CheckBox)control("EwPpsHud")).Checked==(i!=0),"pps");
                    Check(((CheckBox)control("EwTickHud")).Checked==(i!=0),"tick");
                    Check(((CheckBox)control("EwCastHud")).Checked,"cast");
                }
                ((CheckBox)control("EwSharpHud")).Checked=false;
                Check(mode.SelectedIndex==3,"custom");
                ((Button)find("ewDetails")).PerformClick();
                Check(control("EwPpsHud").Visible && control("EwKeyHud").Visible && !control("EwLowMp").Visible,"fold details");
                Check(!preset.Options.Any(o=>o.PropertyName.EndsWith("Label")),"removed shortcut settings");
                host.ClientSize=new Size(980,820);
                Capture(ui,"details");
                ((Button)find("ewDetails")).PerformClick();
                var tick=(ComboBox)control("FirstTick");
                var procs=(ComboBox)control("EwProcs");
                Check(tick.Items.Count==6 && procs.Items.Count==2,"hide diagnostics");
                ((Button)find("ewAdvanced")).PerformClick();
                Check(tick.Items.Count==7 && procs.Items.Count==3 && control("EwGearSpeed").Visible,"advanced");
                ((CheckBox)control("EwGearSpeed")).Checked=true;
                Check(!control("EwGcd").Enabled,"gear");
                tick.SelectedIndex=6;
                ((Button)find("ewAdvanced")).PerformClick();
                Check(tick.SelectedIndex==6&&procs.Items.Count==2,"retain diagnostic");
                tick.SelectedIndex=0;
                mode.SelectedIndex=1;
                ((CheckBox)control("EwGearSpeed")).Checked=false;
                var rt=preset.GetType();
                var model=rt.GetMethod("CreateModel",B);
                object prev=null;
                for(int i=0;i<40;i++){
                    var run=Preset("EwPractice");
                    foreach(var o in preset.Options)o.GetType().GetMethod("ApplyTo",B).Invoke(o,new object[]{run,new Random(4)});
                    var m=model.Invoke(run,null);
                    Type t=m.GetType();
                    Func<string,object> field=n=>t.GetField(n,B).GetValue(m);
                    Func<string,object> prop=n=>t.GetProperty(n,B).GetValue(m,null);
                    Check(m!=prev&&(int)field("Mp")==10000&&(int)field("Element")==0&&(int)field("Charges")==2,"fresh");
                    Check((int)field("Poly")==0&&!(bool)field("Paradox")&&(int)field("Hearts")==0&&!(bool)prop("ThunderProc"),"resources");
                    Check((double)prop("FontRemaining")==0&&(double)prop("LeyRemaining")==0&&(decimal)prop("Pps")==0,"cd pps");
                    t.GetMethod("Start",B).Invoke(m,new object[]{1.0});
                    Check((double)prop("TickIn")==2.5&&(double)field("BaseGcd")==2.42,"phase");
                    t.GetMethod("BeginPps",B).Invoke(m,new object[]{1.0});
                    foreach(uint id in new uint[]{152,157,153,3573,158})t.GetMethod("Resolve",B).Invoke(m,new object[]{id});
                    t.GetMethod("Advance",B).Invoke(m,new object[]{4.5});
                    Check((double)prop("FontRemaining")>0&&(double)prop("LeyRemaining")>0&&(decimal)prop("Pps")>0&&(bool)prop("ThunderProc"),"dirty state");
                    prev=m;
                }
                load(ordinary);
                Check(!ui.Controls.Find("ewProfile",true).Any()&&find("btnRetry").Text=="重复上场"&&ordinary.Options.All(o=>!o.PropertyName.StartsWith("Ew")),"ordinary isolated");
                load(Preset("EwPractice"));
                Check(((ComboBox)find("ewProfile")).SelectedIndex==1,"rebuild");
                host.Close();
            }
            Console.WriteLine("PASS "+count+" demo checks");return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
