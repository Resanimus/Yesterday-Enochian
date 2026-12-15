using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using System.Web.Script.Serialization;
class Verify658
{
 static Assembly lib=Assembly.LoadFrom("Simulant.dll");
 static Type model=lib.GetType("Simulant.Simulation.Runtime.PlayerActions.Legacy658",true);
 const BindingFlags B=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public;
 static object state;
 static void Reset(double phase){state=Activator.CreateInstance(model,B,null,new object[]{phase},null);}
 static object Call(string method,params object[] a){return model.GetMethod(method,B).Invoke(state,a);}
 static int Num(string name){return Convert.ToInt32(model.GetField(name,B).GetValue(state));}
 static bool Flag(string name){return (bool)model.GetProperty(name,B).GetValue(state,null);}
 static int count;
 static void Test(bool ok,string what){if(!ok)throw new Exception("FAIL "+what+" "+model.GetProperty("State",B).GetValue(state,null));count++;}
 static void Advance(double t){Call("Start",t);}
 static void Do(uint id){Test(Call("Resolve",id)==null,"action "+id);}
 static double Cast(uint id){return (double)Call("Cast",id,false,1.0);}
 static void Replay(object[] rows,double phase)
 {
  Reset(phase);
  uint[] keys={152,157,25880,25796,3577,3577,16505,16507,149,157,25797,25880,149,152,3577,16505};
  int index=0;
  foreach(Dictionary<string,object> a in rows){
   double t=Convert.ToDouble(a["time"]);Advance(t);
   var key=keys[index++];var id=(uint)Call("Translate",key);
   var what=phase+" "+a["name"]+" @"+t;
   Test(Num("Mp")==Convert.ToInt32(a["mp"]),what+" MP");
   Test(Num("Element")==Convert.ToInt32(a["af"])-Convert.ToInt32(a["ui"]),what+" AF/UI");
   Test(Flag("Sharp")==(Convert.ToInt32(a["sc"])==1),what+" SC");
   Test(Flag("ThunderProc")==(Convert.ToInt32(a["tc"])==1),what+" TC");
   Test(Num("Paradox")==Convert.ToInt32(a["para"]),what+" PD");
   Test(Call("Check",id)==null,what+" availability");
   var seconds=Cast(id);Test(Math.Abs(seconds-Convert.ToDouble(a["cast"]))<1e-6,what+" cast");
   Advance(t+Math.Max(0,seconds-.5)); Do(id);
   Console.WriteLine("{0:F3} key={1} spell={2} cast={3:F2} {4}",t,key,id,seconds,model.GetProperty("State",B).GetValue(state,null));
  }
  if(phase==1.2){
   Advance(27.28);Test(Num("Mp")==700 && Call("Check",3577u)!=null && Call("Check",16505u)!=null,"negative control");
  }else Test(index==16 && Num("Mp")==0,"final despair");
 }
 static void CheckPps(object[] rows,object[] hits,double gcd,decimal total){
  Reset(2.5);Advance(0);Call("BeginPps",0.0);
  model.GetField("BaseGcd",B).SetValue(state,gcd);
  model.GetField("dotTick",B).SetValue(state,2.58839);
  uint[] ids={152,157,153,25796,3577,3577,16505,16507,149,157,25797,153,149,152,3577,16505};
  int index=0;
  for(int second=1;second<=34;second++){
   while(index<rows.Length){
    var row=(Dictionary<string,object>)rows[index];
    double snapshot=Convert.ToDouble(row["time"])+Math.Max(0,Convert.ToDouble(row["cast"])-.5);
    if(snapshot>=second)break;
    Advance(snapshot);Do(ids[index++]);
   }
   decimal sum=0;
   foreach(Dictionary<string,object> hit in hits)if(Convert.ToDouble(hit["hit"])<second)sum+=Math.Round(Convert.ToDecimal(hit["potency"]),8);
   if(second==34){
    Advance(33.24);
    Test((decimal)Call("PotencyBefore",33.24)==total,"33.24-second total");
   }
   Advance(second);
   decimal live=(decimal)model.GetProperty("Pps",B).GetValue(state,null);
   Test(live==sum/second,"PPS second "+second+" observed "+live+" expected "+sum/second);
   Console.WriteLine("PPS t={0} actual={1:F6} reference={2:F6}",second,live,sum/second);
  }
 }
 static void Options(){
  var ordinary=lib.GetType("Simulant.Content.Training.StrikingDummy",true);
  Test((int)ordinary.GetProperty("Level").GetValue(Activator.CreateInstance(ordinary),null)==100,"ordinary dummy unchanged");
  var dummy=lib.GetType("Simulant.Content.Training.EwPractice",true);
  object ui=Activator.CreateInstance(dummy),run=Activator.CreateInstance(dummy);
  var all=(IList)dummy.GetProperty("Options").GetValue(ui,null);
  var opts=new Dictionary<string,object>();
  foreach(object option in all) opts.Add((string)option.GetType().GetProperty("PropertyName").GetValue(option,null),option);
  Test(!opts.ContainsKey("Endwalker")&&!opts.ContainsKey("Probe90")&&!opts.ContainsKey("SheepCount"),"standalone");
  
  var field=lib.GetType("Simulant.Simulation.SimOptionBase").GetProperty("Control");
  using(var box=new CheckBox())using(var other=new CheckBox())using(var combo=new ComboBox())using(var procs=new ComboBox())using(var assist=new CheckBox()){
   field.SetValue(opts["EwLowMp"],assist,null);
   var numeric=lib.GetType("Simulant.UI.NumericTextBoxEx",true);
   using(var custom=(TextBox)Activator.CreateInstance(numeric))
   using(var gear=new CheckBox()){
    field.SetValue(opts["EwGcd"],custom,null);field.SetValue(opts["EwGearSpeed"],gear,null);
    numeric.GetProperty("DecimalPlaces").SetValue(custom,2,null);
    numeric.GetProperty("Minimum").SetValue(custom,1.88m,null);
    numeric.GetProperty("Maximum").SetValue(custom,2.50m,null);
    foreach(string entered in new string[]{"2.42","2.37","2.50","1.88","2.01"}){
      custom.Text=entered;
      numeric.GetMethod("CommitEdit",B).Invoke(custom,null);
      opts["EwGcd"].GetType().GetMethod("ApplyTo",B).Invoke(opts["EwGcd"],new object[]{run,new Random(0)});
      Test((double)dummy.GetProperty("EwGcd").GetValue(run,null)==double.Parse(entered),"GCD entry "+entered);
    }
    gear.Checked=true;
    opts["EwGearSpeed"].GetType().GetMethod("ApplyTo",B).Invoke(opts["EwGearSpeed"],new object[]{run,new Random(0)});
    Test((bool)dummy.GetProperty("EwGearSpeed").GetValue(run,null),"follow gear mode");
    field.SetValue(opts["EwGcd"],null,null);field.SetValue(opts["EwGearSpeed"],null,null);
   }
   field.SetValue(opts["EwProcs"],procs,null);
   procs.Items.AddRange(new object[]{"random","guaranteed","always"});
   field.SetValue(opts["FirstTick"],combo,null);
   combo.Items.AddRange(new object[]{"2.5","1.2",".5","1.5","2","3","off"});
   foreach(int mode in new int[]{0,1,2,3,5,0}){
    procs.SelectedIndex=mode%3;
    assist.Checked=mode%2==0;
    box.Checked=(mode&1)!=0;other.Checked=(mode&2)!=0;combo.SelectedIndex=mode==5?6:mode==3?1:0;
    foreach(object option in all)option.GetType().GetMethod("ApplyTo",B).Invoke(option,new object[]{run,new Random(0)});
    var lv=(int)dummy.GetProperty("Level").GetValue(ui,null);
    var enabled=lv==90;
    var tick=(int)dummy.GetProperty("FirstTick").GetValue(run,null);
    Test((int)dummy.GetProperty("EwProcs").GetValue(run,null)==new int[]{1,0,2}[mode%3],"proc UI");
    Test((bool)dummy.GetProperty("EwLowMp").GetValue(run,null)==assist.Checked,"low MP option");
    Test(lv==90&&enabled&&tick==(mode==5?0:mode==3?1200:2500),"UI");
    Console.WriteLine("mode={0} level={1} EW={2} tick={3}",mode,lv,enabled,tick);
   }
  }
 }
 [STAThread] static void Main(string[] args){
  try{
   System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
   var json=new JavaScriptSerializer().DeserializeObject(File.ReadAllText(args[0])) as Dictionary<string,object>;
   Replay((object[])json["inputs"],2.5);
   CheckPps((object[])json["inputs"],(object[])json["hits"],2.5,6910.61m);
   var ref242=new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[0]),"run242.json"))) as Dictionary<string,object>;
   CheckPps((object[])ref242["inputs"],(object[])ref242["hits"],2.42,6923.0084m);
   Replay((object[])((Dictionary<string,object>)json["failed"])["inputs"],1.2);
   Options();
   Reset(1.2);Advance(0);Advance(3);Do(152);Advance(6.06);Do(16505);Advance(7.87);Do(154);
   Advance(10.19);Test(Num("Mp")==0,"early ice");Advance(10.21);Test(Num("Mp")==6200,"tick");Advance(13.21);Test(Num("Mp")==10000,"cap");
   Advance(22.869);Test(Num("Element")==-3,"timer");Advance(22.871);Test(Num("Element")==0,"timeout");
   Reset(2.5);Advance(0);Do(152);Advance(14.999);Test(Num("Element")==3,"AF");Advance(15.001);Test(Num("Element")==0&&Call("Check",3577u)!=null,"lost AF");
   Reset(2.5);Advance(0);Do(157);Do(141);Test(Flag("FireProc")&&Cast(152)==0,"F3P");Do(152);Test(!Flag("FireProc"),"spent");
   Do(157);Do(153);Test(Flag("ThunderProc")&&Cast(153)==0,"T3P");Test(Call("Check",157u)!=null,"third charge");Advance(30);Test(Num("Charges")==1,"SC recharge");Advance(40);Test(!Flag("ThunderProc"),"expire");Advance(60);Test(Num("Charges")==2,"both charges");
   Reset(2.5);Advance(0);Do(152);Do(16505);Do(154);Do(3576);Test(Num("Hearts")==3,"hearts");Do(25797);Do(152);Test(Num("Paradox")==1,"fire paradox");Advance(1);Do(158);Advance(1.87);Test(Num("Mp")==0,"delayed font");Advance(1.89);Test(Num("Mp")==3000,"font");Do(3577);Test(Num("Mp")==2200&&Num("Hearts")==2,"F4 heart");
   Reset(2.5);Advance(0);Do(152);Advance(14);Do(141);Advance(28);Do(141);Advance(30);Test(Num("Poly")==1,"poly");Advance(48);Test(Num("Poly")==1&&Num("Element")==0,"retain poly");
   Test((double)Call("Cast",3577u,true,1.0)==0,"triple");Test(Math.Abs((double)Call("Cast",16505u,false,.85)-2.55)<.001,"speed");
   Reset(0);Advance(0);
   Test(Cast(154)==3.5&&Cast(142)==2.5,"B3 and B1 neutral");
   Do(152);Test(Cast(154)==1.75,"B3 from AF3");
   Advance(4);Do(154);Test(Num("Mp")==8000,"B3 no gain");
   Test(Cast(3576)==2.5&&Cast(142)==2.5,"UI3 B4 B1");
   Advance(7);Do(3576);Advance(10);Do(3576);Advance(13);
   Test(Num("Mp")==8000&&Num("Hearts")==3,"B4 twice never restores");
   Advance(20);Test(Num("Element")==0&&Num("Mp")==8000,"diagnostic expiry");
   Reset(2.5);Advance(0);Do(152);Advance(4);Do(16505);Advance(6);Do(154);
   Advance(8.499);Do(3576);Test(Num("Mp")==0,"B4 1 ms before natural tick");
   Advance(8.501);Test(Num("Mp")==6200,"only first tick");Advance(10.99);Do(3576);
   Test(Num("Mp")==6200,"B4 no gain between ticks");Advance(11.501);Test(Num("Mp")==10000,"second tick");
   Call("BeginSpell",3577u,(ushort)10,12.0,2.8,2.5);
   Test((double)model.GetField("CastEnd",B).GetValue(state)==14.8 && (double)model.GetField("GcdEnd",B).GetValue(state)==14.5,"two separate clocks");
   Test(!(bool)Call("SampleGcd",(ushort)9,12.1,2.5,.1),"stale timer");
   Test(!(bool)Call("SampleGcd",(ushort)10,12.1,2.5,1.6),"wrong timer");
   Test((bool)Call("SampleGcd",(ushort)10,12.1,2.48,.1),"real gcd");
   Test(Math.Abs((double)model.GetField("GcdEnd",B).GetValue(state)-14.48)<.0001 && (double)model.GetField("CastEnd",B).GetValue(state)==14.8,"GCD sample independent of cast");
   Call("CancelSpell",(ushort)9);Test(Num("LastSpell")==3577,"ignore stale cancel");Call("CancelSpell",(ushort)10);Test(Num("LastSpell")==0,"cancel");
   foreach(uint key in new uint[]{25880u,156u,153u}){
     Reset(0);Advance(0);var thunder=(uint)Call("Translate",key);
     Test(thunder==(key==156?7420u:153u) && Cast(thunder)==2.5 && Call("Check",thunder)==null,"neutral thunder available");
     Do(thunder);Test(Num("Mp")==9600&&!Flag("ThunderProc"),"plain T3");
     Do(152);Test(!Flag("ThunderProc")&&Cast(thunder)==2.5,"AF no gate");
     Do(154);Test(!Flag("ThunderProc")&&Cast(thunder)==2.5,"UI no gate");
     Do(157);Do(thunder);Test(Num("Mp")==7200 && Flag("ThunderProc") && !Flag("Sharp") && Cast(thunder)==0,"guarantee");
     Advance(3);Do(thunder);Test(Num("Mp")==7200 && !Flag("ThunderProc") && Cast(thunder)==2.5,"same key instant, then hard cast");
     Advance(6);Do(thunder);Test(Num("Mp")==6800,"repeat no gate");
     Reset(0);Advance(0);Do(157);Do(thunder);Advance(3);Do(157);Do(thunder);
     Advance(42.999);Test(Flag("ThunderProc")&&Cast(thunder)==0,"refresh");
     Advance(43.01);Test(!Flag("ThunderProc")&&Cast(thunder)==2.5,"40s expiry");
     Test(Call("ResolveQueued",thunder,true)==null && Num("Mp")==9600,"last frame stays free");
   }
   Reset(1.2);Advance(7);
   var panel=lib.GetType("Simulant.UI.EwClockForm",true);
   Func<double,double,double> elapsed=(remaining,length)=>(double)panel.GetMethod("Elapsed",B).Invoke(null,new object[]{remaining,length});
   Func<double> lengthNow=()=>(double)model.GetProperty("TickLength",B).GetValue(state,null);
   Func<double> tickNow=()=>elapsed((double)model.GetProperty("TickIn",B).GetValue(state,null),lengthNow());
   Test(lengthNow()==1.2 && tickNow()<1e-6,"first tick begins at zero");
   Advance(7.7);Test(Math.Abs(tickNow()-.7)<1e-6,"first tick fills");
   Advance(8.2);Test(lengthNow()==3 && tickNow()<1e-6,"first tick wraps");
   Advance(11.1);Test(Math.Abs(tickNow()-2.9)<1e-6,"3s tick fills");
   Advance(11.2);Test(tickNow()<1e-6,"3s tick wraps");
   Reset(0);Advance(0);Test(Flag("TickPaused") && lengthNow()==0 && tickNow()==0,"paused");
   Test(elapsed(2.5,2.5)==0 && elapsed(1,2.5)==1.5 && elapsed(.125,2.5)==2.375 && elapsed(-.1,2.5)==0,"cast fills and clears");
   Func<string,double> prop=k=>Convert.ToDouble(model.GetProperty(k,B).GetValue(state,null));
   Func<string,double> read=k=>Convert.ToDouble(model.GetField(k,B).GetValue(state));
   Action<string,object> put=(k,v)=>model.GetField(k,B).SetValue(state,v);
   Reset(2.5);Advance(10);
   Test(!(bool)Call("Handles",7559u) && (bool)Call("Handles",7562u),"Surecast returned, Lucid mapped");
   Do(157);Test(Num("Charges")==1 && prop("KeyDelay")==0 && prop("NextCharge")==30 && Flag("Sharp"),"one charge key remains usable with buff");
   Advance(12);Do(157);
   Test(Num("Charges")==0 && prop("KeyDelay")==28 && read("SharpEnd")==42 && Call("Check",157u)!=null,"refresh only and preserve recharge");
   Advance(14);Do(153);Test(!Flag("Sharp") && Flag("ThunderProc"),"one guaranteed effect");
   Advance(17);Do(153);Test(!Flag("ThunderProc")&&!Flag("Sharp"),"no second effect");
   Advance(39.999);Test(Num("Charges")==0,"not before deadline");
   Advance(40);Test(Num("Charges")==1 && prop("KeyDelay")==0 && prop("NextCharge")==30,"first serial charge");
   Advance(70);Test(Num("Charges")==2 && prop("NextCharge")==0,"second serial charge");
   Reset(0);Advance(0);put("Mp",1000);put("lucidTick",.5);Do(7562);
   Advance(.5);Test(!Flag("Lucid") && Num("Mp")==1000,"before application");
   Advance(.624);Test(Flag("Lucid") && Call("Check",7562u)!=null,"lucid active and on cooldown");
   Advance(3.5);Test(Num("Mp")==1550,"lucid alone +550");
   Advance(21.5);Test(Num("Mp")==4850 && Num("lucidCount")==7,"seven ticks");
   Advance(25);Test(Num("Mp")==4850 && !Flag("Lucid"),"lucid expired");
   Advance(60);Test(Call("Check",7562u)==null,"lucid ready");
   Reset(0);Advance(0);put("lucidTick",1.0);Do(152);Do(16505);Do(7562);
   Advance(4);Test(Num("Mp")==0&&Num("lucidCount")==2,"AF blocks lucid");
   Do(149);Advance(7);Test(Num("Mp")==550,"UI lucid resumes from 0");
   Reset(1);Advance(0);Do(152);Do(16505);Do(149);put("lucidTick",1.0);Do(7562);
   Advance(1);Test(Num("Mp")==3750,"UI1 +3200 and +550 exactly once");
   Advance(7);Test(Num("Mp")==10000,"lucid cap");
   Reset(0);Advance(0);put("ProcMode",2);put("dotTick",1.0);Do(153);
   Advance(1);Test(!Flag("ThunderProc"),"no tick before dot applied");
   Advance(4);Test(Flag("ThunderProc") && Cast(153)==0 && read("ThunderEnd")==44,"first dot tick");
   Advance(31);Test(read("ThunderEnd")==71,"tenth dot tick");
   Advance(34);Test(read("ThunderEnd")==71,"no 11th tick");
   Advance(71);Test(!Flag("ThunderProc"),"natural TC expiry");
   Reset(0);Advance(0);put("ProcMode",2);put("dotTick",2.0);Do(153);
   Advance(2);Test(Call("ResolveQueued",153u,false)==null && Flag("ThunderProc") && Num("Mp")==9200,"mid-cast proc retained and normal cost");
   var resize=lib.GetType("Simulant.Core.SimActionService").GetMethod("EwNativeDuration",B);
   Func<float,float,float,bool,float> duration=(planned,before,progress,proc)=>(float)resize.Invoke(null,new object[]{planned,before,progress,proc});
   Test(Math.Abs(duration(0,2.37f,.032f,true)-.042f)<.0001,"instant Sleep near end");
   Test(duration(2.37f,2.37f,.032f,false)==2.37f,"no proc full duration");
   Test(duration(0,2.37f,2.4f,true)==0 && duration(0,0,0,true)==0,"stale or missing cast ignored");
   foreach(int mp in new int[]{0,1,399,400,401,550,700,799,800,1000,10000}){
     foreach(bool tc in new bool[]{false,true}){
       Reset(0);Advance(0);put("Mp",mp);put("ThunderEnd",tc?40.0:0.0);
       Test(prop("ThunderCost")== (tc?0:400),"TC price");
       Test(prop("ThunderModifier")== (mp>=800?0:tc?-100:mp>=400?-50:0),"native input assistance "+mp+" TC="+tc);
       Test((Call("Check",153u)==null)==(tc||mp>=400),"actual TC check");
       Test((Call("Check",152u)==null)==(mp>=2000),"other costs remain enforced");
       put("LowMpAssist",false);Test(prop("ThunderModifier")==0,"assist opt-out");
       put("LowMpAssist",true);
       Test((Call("ResolveQueued",153u,tc)==null)==(tc||mp>=400),"TC resolve threshold");
       Test(Num("Mp")== (tc||mp<400?mp:mp-400),"no double charge");
     }
   }
   Reset(0);Advance(0);Do(152);
   for(int i=1;i<=4;i++){Advance(2.5*i);Do(141);}
   Test(Num("Mp")==1600,"fire window");
   for(int i=1;i<=3;i++){Advance(10+2.5*i);Do(153);}
   Test(Num("Mp")==400 && prop("ThunderModifier")==-50,"400 bridge");
   Do(157);Advance(20);Do(153);
   Test(Num("Mp")==0 && prop("ThunderModifier")==-100 && Flag("ThunderProc"),"zero bridge");
   Advance(22.5);Do(153);Test(Num("Mp")==0 && prop("ThunderModifier")==0,"free at zero then clean");
   Reset(0);Advance(0);Do(154);Do(3576);Do(152);
   Test(Flag("FireParadox")&&Flag("NativeParadox")&&(uint)Call("PlanKey",141u)==25797u,"AF routes Fire");
   foreach(double speed in new double[]{1,.9488,.85,.804}){
     Test((double)Call("Cast",25797u,false,speed)==(double)Call("Cast",141u,false,speed),"AF PD equal cast");
     Test((double)Call("Cast",25797u,true,speed)==0,"swift/triple");
   }
   int initial=Num("Mp");Do(157);Do((uint)Call("PlanKey",141u));
   Test(Num("Hearts")==3 && Num("Mp")==initial-1600 && Num("Paradox")==0 && Flag("FireProc"),"PD preserves hearts and triggers firestarter");
   Test((uint)Call("PlanKey",141u)==141u,"returns Fire");
   Do(154);Test(Flag("NativeParadox")&&!Flag("FireParadox")&&Cast(25797)==0,"ice PD instant");
   initial=Num("Mp");Do(25797);Test(Num("Mp")==initial,"ice PD free");
   Do(149);Test(Flag("FireParadox") && Num("Element")==1 && Cast(25797)==2.5,"AF1 PD");
   uint saved=(uint)Call("PlanKey",141u);Advance(16);
   Test(Call("ResolveQueued",saved,false)!=null && Num("Element")==0,"expired cast cannot become Fire");
   // Native PD must follow the held resource, not the sign of the gauge.
   foreach(uint entry in new uint[]{149u,152u}){
    for(int ice=1;ice<=3;ice++)for(int hearts=0;hearts<=3;hearts++){
     Reset(0);Advance(0);put("Element",-ice);put("Hearts",hearts);put("Expires",15.0);
     Do(entry);
     bool eligible=ice==3&&hearts==3;
     Test(Flag("NativeParadox")==eligible && Flag("FireParadox")==eligible,"UI"+ice+" hearts="+hearts+" entry="+entry);
     Test((Call("Check",25797u)==null)==eligible,"eligible native key");
    }
   }
   Reset(0);Advance(0);Do(152);Do(154);Do(3576);Do(25797);
   Test(!Flag("NativeParadox") && Num("Element")==-3 && Num("Hearts")==3,"spent ice proc before swap");
   Advance(.5);Do(149);Test(Flag("NativeParadox") && Num("Element")==1,"log UI3 to AF1");
   Test((uint)Call("PlanKey",25797u)==25797u,"native PD accepted");
   put("Mp",10000);
   Call("BeginSpell",25797u,(ushort)31,.5,2.01,2.016);
   Advance(1.1);Call("CancelSpell",(ushort)31);
   Test(Flag("NativeParadox")&&Num("Mp")==10000&&Num("Hearts")==3&&Num("LastSpell")==0,"pre-snapshot cancel retains PD");
   Advance(3);Call("BeginSpell",25797u,(ushort)32,3.0,2.01,2.016);
   Advance(4.51);Do(25797);
   Test(!Flag("NativeParadox") && Num("Mp")==8400 && Num("Hearts")==3 && Num("Element")==2,"recorded 23:02:13 settlement");
   Test(Call("Check",25797u)!=null,"no second PD");
   Reset(0);Advance(0);Do(154);Do(3576);Do(152);
   Test(Flag("NativeParadox")&&Num("Element")==3,"UI3 to AF3");
   Advance(15.01);Test(!Flag("NativeParadox") && Num("Element")==0,"expire native icon");
   var choose=lib.GetType("Simulant.Core.SimActionService").GetMethod("ParadoxProc",B);
   foreach(int e in new int[]{-3,-1,0,1,2,3})foreach(bool sw in new bool[]{false,true})foreach(bool tri in new bool[]{false,true}){
     var result=choose.Invoke(null,new object[]{e,sw,tri}).ToString();
     Test(result==(e<=0?"None":sw?"Swiftcast":tri?"Triplecast":"None"),"PD priority "+e);
   }
   for(int n=188;n<=250;n++){
    int value=(int)Call("SpeedForGcd",n/100.0,400,1900);
    int tier=(value-400)*130/1900;
    Test(value>=400 && value<=4000 && (1000-tier)/4==n,"GCD roundtrip "+n);
    foreach(int[] level in new int[][]{new int[]{400,1900},new int[]{420,2780}}){
      int speed=(int)Call("SpeedForGcd",n/100.0,level[0],level[1]);
      int observed=(int)Call("ExpectedRecast",speed,level[0],level[1]);
      Test((bool)Call("GcdMatches",n/100.0,observed),"native GCD "+n+" "+level[0]);
    }
    Test(Math.Abs((double)Call("Cast",141u,false,(1000-tier)/1000.0)-n/100.0)<1e-7,"GCD Fire "+n);
   }
   Test((int)Call("SpeedForGcd",2.42,400,1900)==868,"2.42 stat");
   Test((double)Call("Cast",25797u,false,.968)==2.42,"2.42 fire PD");
   Test((double)Call("Cast",3577u,false,.968)==2.71,"2.42 fire IV");
   Test((double)Call("Cast",141u,false,.968*.85)==2.05,"2.42 Ley Lines");
   Reset(0);Advance(10);Call("BeginPps",10.0);put("BaseGcd",2.42);put("dotTick",12.0);Do(153);
   Advance(11.99);Test(prop("Pps")==0,"delayed hit and refresh once a second");
   Advance(12);Test(prop("Pps")==25,"boundary dot not counted until next second");
   Call("BeginPps",12.1);Advance(12.99);Test(prop("Pps")==25,"PPS held during partial second");
   Advance(13);Test(Math.Abs(prop("Pps")-(50+35*1.032)/3)<1e-8,"2.42 dot strength and timer not restarted");
   Reset(0);Advance(0);Call("BeginPps",0.0);Call("BeginSpell",152u,(ushort)1,0.0,3.38,2.42);Call("CancelSpell",(ushort)1);
   Advance(8);Test(prop("Pps")==0,"cancelled cast and fresh pull zero");
   Test(Call("Resolve",3577u)!=null,"failed cast rejected");Advance(12);Test(prop("Pps")==0,"failed cast adds nothing");
   Reset(0);Advance(1);Do(3573);Test(prop("LeyRemaining")==120,"one Ley Lines");
   Test(Call("Resolve",3573u)!=null,"no second Ley Lines");Advance(120.999);
   Test(Call("Check",3573u)!=null,"Ley not ready");Advance(121);Do(3573);
   Reset(0);Advance(0);Call("BeginPps",0.0);
   Test(Call("Check",159u)!=null && Call("Check",162u)!=null,"stance gates");
   foreach(uint id in new uint[]{159,162,25794,25795}){
    Test((bool)Call("Handles",id) && (bool)Call("IsSpell",id),"routed "+id);
    Test((double)Call("Cast",id,true,.968)==0,"instant "+id);
   }
   Test(Cast(159)==2.8 && Cast(162)==4 && Cast(25794)==3 && Cast(25795)==3,"base AoE casts");
   Test((double)Call("Cast",162u,false,.968)==3.87,"Flare 2.42");
   Do(25795);Test(Num("Mp")==9200 && Num("Element")==-3 && Cast(25794)==1.5,"HB2");
   Advance(3);Do(159);Test(Num("Hearts")==3 && Num("Mp")==9200 && Num("Expires")==15,"Freeze");
   Advance(6);Do(25794);Test(Num("Paradox")==1 && Num("Element")==3 && Num("Hearts")==3 && Num("EnhancedFlare")==0,"HF2 cross");
   Advance(9);Do(25794);Test(Num("Mp")==7700 && Num("Hearts")==2 && Num("EnhancedFlare")==1,"HF2 AF");
   Advance(13);Do(162);Test(Num("Mp")==2618 && Num("Hearts")==0 && Num("Element")==3,"Flare hearts");
   Advance(17);Do(162);Test(Num("Mp")==0 && Num("EnhancedFlare")==1,"second enhanced Flare");
   Advance(19);Test(Math.Abs(prop("Pps")*19-(140+1.23*(120+140*.7+1.8*(140+280*2))))<1e-7,"AoE primary target");
   Test(Cast(25795)==1.5,"HB2 half");Do(25795);Test(Num("EnhancedFlare")==0 && Num("Mp")==0,"ice resets enhancement");
   Reset(0);Advance(0);Do(152);put("Mp",799);Test(Call("Resolve",162u)!=null,"Flare minimum");
   put("Mp",800);Call("BeginPps",0.0);Do(162);Advance(2);
   Test(Num("Mp")==0 && Math.Abs(prop("Pps")*2-220*1.8*1.23)<.00001,"unbuffed Flare");
   Reset(0);Advance(0);Do(25794);Do(25794);Advance(15);Test(Num("EnhancedFlare")==0,"timeout");
   Call("BeginSpell",162u,(ushort)22,16.0,3.87,2.42);
   Test(!(bool)Call("SampleCast",(ushort)21,17.0,3.87,1.1),"stale sequence");
   Test(!(bool)Call("SampleCast",(ushort)22,17.0,2.0,1.1),"different duration");
   Test((bool)Call("SampleCast",(ushort)22,17.0,3.87,1.1) && Math.Abs((double)model.GetField("CastEnd",B).GetValue(state)-19.77)<1e-6,"native clock");
   Test(Math.Abs((float)Call("LeyElapsed",2,240f,120.027f,.002)-.002)<.0001,"full Ley timer");
   Test(Math.Abs((float)Call("LeyElapsed",2,240f,88.198f,.004)-.004)<.0001,"R8 second Ley timer");
   Test((float)Call("LeyElapsed",1,120f,88f,.01)==88f,"ignore single charge timer");
   Test((float)Call("LeyElapsed",2,240f,88f,9.0)==88f,"ignore late callback");
   Test((float)Call("LeyElapsed",2,180f,88f,.01)==88f,"ignore unexpected timer");
   Reset(0);Advance(24.050);Do(152);Do(16505);Do(158);Advance(24.929);
   Test(Num("Mp")==0,"font not early");Advance(24.931);Test(Num("Mp")==3000,"font applied once");
   foreach(double at in new double[]{124.050,126.908,127.975,129.078,130.939,144.049}){
    Advance(at);
    Test(Call("Resolve",158u)!=null && Math.Abs(prop("FontRemaining")-(144.05-at))<1e-7,"R10 rejected early input "+at);
   }
   Advance(144.050);Do(158);Advance(144.931);Test(Num("Mp")==6000,"font ready at 120");
   Test((bool)Call("MirrorFont",158u,true,1,100f,.034f,.01),"100 to 120");
   Test(!(bool)Call("MirrorFont",158u,true,1,120f,.034f,.01),"already 120");
   Test(!(bool)Call("MirrorFont",157u,true,1,100f,.034f,.01),"different action");
   Test(!(bool)Call("MirrorFont",158u,false,1,100f,.034f,.01),"inactive");
   Test(!(bool)Call("MirrorFont",158u,true,1,100f,88f,.01),"old timer");
   Test(!(bool)Call("MirrorFont",158u,true,2,100f,.034f,.01),"unknown charges");
   Reset(0);Advance(0);put("dotTick",2.0);Call("BeginPps",0.0);
   Test((uint)Call("PlanKey",156u)==7420 && (uint)Call("PlanKey",25880u)==153,"T4 and T3 bindings");
   Test((double)Call("Cast",7420u,false,.968)==2.42 && (double)Call("Cast",7420u,true,.968)==0,"T4 speed and instant");
   Do(7420);Advance(1.10);Test(read("dotEnd")==0,"pending T4");Advance(2.01);
   Test(Math.Abs(read("dotEnd")-19.1333333)<1e-5,"18s T4");
   Advance(21);Test(Math.Abs(prop("Pps")*21-170)<.0001,"T4 six 20 ticks plus 50");
   Reset(0);Advance(0);put("dotTick",2.0);Call("BeginPps",0.0);Do(157);Do(153);
   Advance(2.5);Test(Cast(7420)==0,"T3 proc to T4");put("Mp",0);Do(7420);
   Test(!Flag("ThunderProc") && Num("Mp")==0,"free T4 at zero");
   Advance(23);Test(Math.Abs(prop("Pps")*23-(50+35+170+6*20))<.0001,"T4 replaces T3, enhanced");
   Reset(0);Advance(0);put("dotTick",2.0);Call("BeginPps",0.0);Do(157);Do(7420);
   Advance(2.5);Test(Cast(153)==0,"T4 proc to T3");Do(153);
   Advance(35);Test(Math.Abs(prop("Pps")*35-(50+20+400+10*35))<.0001,"T3 replaces T4");
   Reset(0);Advance(0);put("dotTick",2.0);put("ProcMode",2);Do(7420);
   Advance(2.1);Test(Flag("ThunderProc"),"forced TC from T4");Advance(20.1);Test(read("ThunderEnd")==57,"no seventh proc");
   Console.WriteLine("PASS "+count+" checks on packaged Simulant.dll");
  }catch(Exception e){for(;e!=null;e=e.InnerException)Console.WriteLine(e.ToString());Environment.ExitCode=1;}
 }
}
