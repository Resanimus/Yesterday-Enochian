using System;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Threading;
class CheckPanel{
 [STAThread] static void Main(){
 try {
 var asm=Assembly.Load(File.ReadAllBytes("Simulant.dll"));
 const BindingFlags b=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 var type=asm.GetType("Simulant.Simulation.Runtime.PlayerActions.Legacy658",true);
 var state=Activator.CreateInstance(type,b,null,new object[]{2.50},null);
 type.GetField("BaseGcd",b).SetValue(state,2.42);
 type.GetMethod("Start",b).Invoke(state,new object[]{0.0});
 type.GetMethod("BeginPps",b).Invoke(state,new object[]{0.0});
 type.GetField("dotTick",b).SetValue(state,2.58839);
 type.GetMethod("Resolve",b).Invoke(state,new object[]{152u});
 type.GetMethod("Resolve",b).Invoke(state,new object[]{157u});
 type.GetMethod("Resolve",b).Invoke(state,new object[]{153u});
 type.GetMethod("Advance",b).Invoke(state,new object[]{6.8});
 type.GetMethod("BeginSpell",b).Invoke(state,new object[]{3577u,(ushort)1,5.1,2.8,2.5});
 type.GetMethod("SampleGcd",b).Invoke(state,new object[]{(ushort)1,6.8,2.5,1.7});
 var service=Activator.CreateInstance(asm.GetType("Simulant.Core.SimActionService",true),b,null,new object[]{null},null);
 using(var form=(Form)Activator.CreateInstance(asm.GetType("Simulant.UI.EwClockForm",true),b,null,new object[]{state,service},null)){
 var test=Activator.CreateInstance(type,b,null,new object[]{2.50},null);
 type.GetMethod("Start",b).Invoke(test,new object[]{0.0});
 using(var pane=(Form)Activator.CreateInstance(asm.GetType("Simulant.UI.EwClockForm",true),b,null,new object[]{test,service},null)){
 for(int j=1;j<=2;j++){
 type.GetMethod("Resolve",b).Invoke(test,new object[]{157u});
 type.GetMethod("Advance",b).Invoke(test,new object[]{j*1.8});
 using(var img=new Bitmap(pane.Width,pane.Height)){pane.DrawToBitmap(img,pane.ClientRectangle);img.Save("sharp"+j+".png");}
 }
 }
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("timer.png");Console.WriteLine("OK "+form.Size);}
 type.GetMethod("Resolve",b).Invoke(state,new object[]{154u});
 type.GetMethod("Advance",b).Invoke(state,new object[]{7.2});
 type.GetMethod("BeginSpell",b).Invoke(state,new object[]{3576u,(ushort)2,6.8,2.5,2.5});
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("ice.png");}
 type.GetMethod("Resolve",b).Invoke(state,new object[]{3576u});
 type.GetMethod("Resolve",b).Invoke(state,new object[]{25797u});
 type.GetMethod("Resolve",b).Invoke(state,new object[]{152u});
 type.GetMethod("Resolve",b).Invoke(state,new object[]{153u});
 type.GetMethod("Advance",b).Invoke(state,new object[]{9.5});
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("ready.png");}
 var pd=type.GetMethod("PlanKey",b).Invoke(state,new object[]{25797u});
 type.GetMethod("BeginSpell",b).Invoke(state,new object[]{pd,(ushort)3,9.5,2.42,2.42});
 type.GetMethod("Advance",b).Invoke(state,new object[]{10.6});
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("paradox.png");}
 var area=Activator.CreateInstance(type,b,null,new object[]{2.50},null);
 type.GetField("BaseGcd",b).SetValue(area,2.42);
 type.GetMethod("Start",b).Invoke(area,new object[]{0.0});
 type.GetMethod("BeginPps",b).Invoke(area,new object[]{0.0});
 type.GetMethod("Resolve",b).Invoke(area,new object[]{3573u});
 type.GetMethod("Advance",b).Invoke(area,new object[]{2.62});
 type.GetMethod("Resolve",b).Invoke(area,new object[]{25795u});
 type.GetMethod("BeginSpell",b).Invoke(area,new object[]{159u,(ushort)4,3.15,2.30,2.057});
 type.GetMethod("Advance",b).Invoke(area,new object[]{4.25});
 type.GetMethod("SampleCast",b).Invoke(area,new object[]{(ushort)4,4.25,2.30,1.12});
 type.GetMethod("SampleGcd",b).Invoke(area,new object[]{(ushort)4,4.25,2.057,1.12});
 using(var areaForm=(Form)Activator.CreateInstance(asm.GetType("Simulant.UI.EwClockForm",true),b,null,new object[]{area,service},null))
 using(var img=new Bitmap(areaForm.Width,areaForm.Height)){areaForm.DrawToBitmap(img,areaForm.ClientRectangle);img.Save("area.png");}
 type.GetMethod("Resolve",b).Invoke(state,new object[]{157u});
 type.GetField("Mp",b).SetValue(state,400);
 type.GetMethod("Resolve",b).Invoke(state,new object[]{153u});
 type.GetMethod("Advance",b).Invoke(state,new object[]{12.0});
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("zero.png");}
 type.GetMethod("Advance",b).Invoke(state,new object[]{60.0});
 using(var img=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(img,form.ClientRectangle);img.Save("idle.png");}
 foreach(int stance in new int[]{-1,-2,-3,1,2,3}){
   type.GetField("Element",b).SetValue(state,stance);
   type.GetField("Expires",b).SetValue(state,67.5);
   using(var img=new Bitmap(form.Width,form.Height)){
     form.DrawToBitmap(img,form.ClientRectangle);
     int s=form.Width/21;
     var active=stance<0?Color.FromArgb(88,174,255):Color.FromArgb(255,89,97);
     for(int i=0;i<3;i++){
       var expected=i<Math.Abs(stance)?active:Color.FromArgb(58,65,86);
       if(img.GetPixel((7+i*4)*s,5*s).ToArgb()!=expected.ToArgb())throw new Exception("wrong stack "+stance);
     }
     if(img.GetPixel(10*s,(int)(6.12*s)).ToArgb()!=active.ToArgb() ||
       img.GetPixel(12*s,(int)(6.12*s)).ToArgb()==active.ToArgb())throw new Exception("wrong countdown "+stance);
     img.Save("stance"+stance+".png");
   }
 }
 Console.WriteLine("PASS 6 elemental stack and independent countdown renders");
 }
 var trace=asm.GetType("Simulant.Core.EwTrace",true);
 var m=trace.GetMethod("Write",b);
 for(int i=0;i<100;i++)m.Invoke(null,new object[]{"[EW658] offline-test "+i});
 Thread.Sleep(500);
 var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Simulant","EW658",(string)trace.GetField("Filename",b).GetValue(null));
 Console.WriteLine(path);
 if(File.ReadAllLines(path).Length!=100)throw new Exception("missing diagnostic lines");
 Console.WriteLine("PASS byte-loaded DLL trace");
 }catch(Exception e){for(;e!=null;e=e.InnerException)Console.WriteLine(e.GetType().Name+" "+e.Message);Environment.ExitCode=1;}
 }
}
