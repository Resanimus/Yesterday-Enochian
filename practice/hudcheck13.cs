using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Xml.Serialization;
using Simulant.Game.Data;

class Hud13 {
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongW")]
 static extern int GetWindowLong(IntPtr h,int index);
 const BindingFlags B=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
 static Assembly dll=typeof(GameDataService).Assembly;
 static Type hud=dll.GetType("Simulant.UI.EwHudPiece",true),model=dll.GetType("Simulant.Simulation.Runtime.PlayerActions.Legacy658",true);
 static int count;
 static Type layout=hud.BaseType, panel=dll.GetType("Simulant.UI.EwClockForm",true);
 static uint[] spells={141,142,152,153,154,159,162,3576,3577,16505,25794,25795,25797,7420};
 static void Stress(Form f,uint key,object state){
  hud.GetField("editing",B).SetValue(f,false);
  hud.GetField("clock",B).SetValue(f,0.0);
  Put(state,"Time",0.0);Put(state,"Charges",0);Put(state,"GcdLength",2.42);
  foreach(int size in new[]{26,48,50,52,108}){
   f.ClientSize=new Size(size,(int)Math.Round(size*1.26));
   using(var temp=new Bitmap(f.Width,f.Height)){
    for(int i=0;i<600;i++){
     double x=i<300?i/360000.0:(i-300)/299.0;
     Put(state,"chargeAt",x*30);Put(state,"GcdEnd",x*2.42);
     f.DrawToBitmap(temp,f.ClientRectangle);
     Test(!(bool)hud.GetField("paintReported",B).GetValue(f),"GDI+ sweep "+i);
    }
   }
  }
 }

 static void Test(bool ok,string name){if(!ok)throw new Exception(name);count++;}
 static Rectangle Fit(uint key,Rectangle? r,Rectangle a){return (Rectangle)layout.GetMethod("Fit",B).Invoke(null,new object[]{key,r,a});}
 static bool Visible(uint id,double cast,double left){return (bool)hud.GetMethod("CastVisible",B).Invoke(null,new object[]{id,cast,left});}
 static void Put(object state,string name,object value){model.GetField(name,B).SetValue(state,value);}
 static void Render(Form f,Graphics g,int x,int y){
  using(var img=new Bitmap(f.Width,f.Height)){
    f.DrawToBitmap(img,f.ClientRectangle);
    g.DrawImageUnscaled(img,x,y);
  }
 }
 [STAThread]static int Main(string[] args){
  try{
   var elem=dll.GetType("Simulant.UI.EwElementForm",true);var tick=dll.GetType("Simulant.UI.EwTickForm",true);
   Test(hud.GetField("keyLabel",B)==null && hud.GetField("keyFont",B)==null,"removed icon shortcut renderer");
   Test(model.GetField("ThunderLabel",B)==null&&model.GetField("Thunder4Label",B)==null&&model.GetField("SharpLabel",B)==null,"no stored shortcuts");
   var slide=dll.GetType("Simulant.UI.EwSlideFrame",true);
   Func<double,bool> green=v=>(bool)slide.GetMethod("Green",B).Invoke(null,new object[]{v});
   Test(!green(0)&&green(.499999)&&!green(.5)&&!green(.501),"strict half-second");
   foreach(double total in new double[]{0,.3,.5,1.45,2.42,3.87}){
    var w=(float)slide.GetMethod("WindowWidth",B).Invoke(null,new object[]{183f,total});
    Test(Math.Abs(w-(total==0?0:183*Math.Min(1,.5/total)))<.001,"slide width");
   }
   var screen=new Rectangle(-1600,50,1500,1000);
   foreach(uint key in new uint[]{25797,153,3574})foreach(int wide in new int[]{-1,30,52,1000}){
    var r=Fit(key,new Rectangle(9999,-1,wide,500),screen);
    Test(screen.Contains(r),"clamp");Test(key==25797?r.Width>r.Height:r.Height==r.Width,"shape");
   }
   Test(Visible(25797,2.42,.01)&&Visible(153,2.42,2.42),"cast");
   Test(!Visible(25797,0,0)&&!Visible(153,0,.1)&&Visible(3577,2.71,1.1)&&!Visible(25797,2.42,-.1),"hidden");
   foreach(int wide in new[]{1280,1366,1440,1600,1920,2560,3840}){
    var client=new Rectangle(0,0,wide,wide*9/16);
    var occupied=new System.Collections.Generic.List<Rectangle>();
    foreach(uint key in new uint[]{0,1,2,3,25797,153,7420,3574}){
     var face=Fit(key,null,client);
     Test(client.Contains(face),"initial on screen");
     foreach(var other in occupied)Test(!other.IntersectsWith(face),"default overlap "+wide+" "+key);
     occupied.Add(face);
    }
   }
   var xml=new XmlSerializer(typeof(Simulant.Configuration));
   var cfg=new Simulant.Configuration();
   cfg.EwTickBounds=new Rectangle(660,400,244,26);cfg.EwElementBounds=new Rectangle(70,45,56,38);cfg.EwThunder4Bounds=new Rectangle(850,912,50,50);cfg.EwClockBounds=new Rectangle(50,60,420,260);cfg.EwCastBounds=new Rectangle(200,700,270,55);cfg.EwThunderBounds=new Rectangle(400,500,48,48);cfg.EwSharpBounds=new Rectangle(600,500,48,48);
   using(var ms=new MemoryStream()){
    xml.Serialize(ms,typeof(Simulant.Configuration).GetMethod("Copy",B).Invoke(cfg,null));ms.Position=0;
    var loaded=(Simulant.Configuration)xml.Deserialize(ms);
    Test(loaded.EwTickBounds==cfg.EwTickBounds&&loaded.EwClockBounds==cfg.EwClockBounds&&loaded.EwCastBounds==cfg.EwCastBounds&&loaded.EwThunderBounds==cfg.EwThunderBounds&&loaded.EwSharpBounds==cfg.EwSharpBounds,"config roundtrip");
   }
   using(var gd=new GameDataService(args[0]))
   using(var bmp=new Bitmap(510,220))
   using(var g=Graphics.FromImage(bmp)){
    g.Clear(Color.FromArgb(55,53,64));
    var state=Activator.CreateInstance(model,B,null,new object[]{2.50},null);
    foreach(uint key in new uint[]{25797,153,3574,7420,0,2,1,3}){
     Rectangle? committed=null;
     Action<uint,Rectangle> onSave=(k,r)=>{ Test(k==key,"correct save slot");committed=r; };
     using(var f=(Form)(key==0?Activator.CreateInstance(panel,B,null,new object[]{state,null,null,onSave},null):Activator.CreateInstance(key==1?tick:key==2?elem:key==3?dll.GetType("Simulant.UI.EwPpsForm",true):hud,B,null,key<=3?new object[]{state,null,onSave}:new object[]{key,state,null,onSave},null))){
      if(key>3){
      hud.GetMethod("LoadIcons",B).Invoke(f,new object[]{gd});
      var icon=(Bitmap)hud.GetField("icon",B).GetValue(f);
      Console.WriteLine("icon "+key+" "+icon.Width+"x"+icon.Height);
      f.ClientSize=Fit(key,null,screen).Size;}
      var prop=layout.GetProperty("CreateParams",B);
      int flags=((CreateParams)prop.GetValue(f,null)).ExStyle;
      Test((flags&0x08080020)==0x08080020,"clickthrough");
      Put(state,"Expires",15.00);Put(state,"Element",3);var frame=layout.GetMethod("Present",B);
      var offscreen=new Rectangle(-21000,-21000,1400,900);
      Put(state,"LastSpell",25797u);Put(state,"CastLength",2.42);Put(state,"CastEnd",2.42);
      foreach(bool editing in new[]{false,true,false}){
       frame.Invoke(f,new object[]{offscreen,editing,0.0});
       var actual=GetWindowLong(f.Handle,-20);
       Test(f.Visible&&offscreen.Contains(f.Bounds),"relative placement");
       Test((actual&0x08080000)==0x08080000&&((actual&0x20)!=0)==!editing,"actual clickthrough "+actual);
       if(editing){
        foreach(var button in new[]{MouseButtons.Left,MouseButtons.Right}){
         var before=f.Bounds;
         var evt=new object[]{new MouseEventArgs(button,1,5,5,0)};
         layout.GetMethod("OnMouseDown",B).Invoke(f,evt);
         var origin=Control.MousePosition; origin.Offset(-12,-8);
         layout.GetField("dragStart",B).SetValue(f,origin);
         layout.GetMethod("OnMouseMove",B).Invoke(f,evt);
         Test(button==MouseButtons.Left ? f.Location!=before.Location : f.Width!=before.Width,"drag or resize");
         layout.GetMethod("OnMouseUp",B).Invoke(f,evt);
         Test(committed.HasValue&&committed.Value.X==f.Left-offscreen.Left&&committed.Value.Width==f.Width,"commit relative layout");
        }
        f.Size=Fit(key,null,offscreen).Size;
       }
      }
      using(var option=new CheckBox()){
       string bound=null;
       var mouse=new MouseEventArgs(MouseButtons.Middle,1,5,5,0);
       option.Checked=true;
       Func<string,CheckBox> binder=name=>{bound=name;return option;};
       layout.GetMethod("BindVisibility",B).Invoke(f,new object[]{binder});
       Test(bound==(key==0?"EwClock":key==1?"EwTickHud":key==2?"EwElementHud":key==3?"EwPpsHud":key==7420?"EwThunder4Hud":key==153?"EwKeyHud":key==3574?"EwSharpHud":"EwCastHud"),"independent toggle");
       frame.Invoke(f,new object[]{offscreen,true,0.0});
       layout.GetMethod("OnMouseDown",B).Invoke(f,new object[]{mouse});
       Test(!option.Checked,"middle hides");
       frame.Invoke(f,new object[]{offscreen,false,0.0}); Test(!f.Visible,"hidden when locked");
       frame.Invoke(f,new object[]{offscreen,true,0.0}); Test(f.Visible,"edit hidden");
       using(var ghost=new Bitmap(f.Width,f.Height)) f.DrawToBitmap(ghost,f.ClientRectangle);
       layout.GetMethod("OnMouseDown",B).Invoke(f,new object[]{mouse});
       frame.Invoke(f,new object[]{offscreen,false,0.0}); Test(f.Visible&&option.Checked,"middle restores");
       option.Checked=false;frame.Invoke(f,new object[]{offscreen,false,0.0});Test(!f.Visible,"option hides");
       option.Checked=true;frame.Invoke(f,new object[]{offscreen,false,0.0}); Test(f.Visible,"option restores");
      }
      model.GetMethod("CancelSpell",B).Invoke(state,new object[]{(ushort)0});
      frame.Invoke(f,new object[]{offscreen,false,0.01});
      Test(f.Visible==(key!=25797),"cancel");
      layout.GetMethod("SuspendHud",B).Invoke(f,null);
      Test(!f.Visible,"background");
      if(key==3){
       foreach(int width in new[]{1280,1920,2560,3840}){
        var client=new Rectangle(-width,0,width,width*9/16);
        Test(client.Contains(Fit(key,new Rectangle(9999,9999,888,72),client)),"clamp pps");
       }
       f.ClientSize=new Size(142,32);
       model.GetProperty("Pps",B).SetValue(state,253.69m,null);
       using(var b=new Bitmap(142,32)){ f.DrawToBitmap(b,f.ClientRectangle); b.Save("pps.png"); }
       continue;
      }
      if(key==2){
       f.ClientSize=new Size(56,38);
       using(var b=new Bitmap(152,56))using(var canvas=Graphics.FromImage(b)){
        canvas.Clear(Color.FromArgb(2,1,4));
        Render(f,canvas,7,9);Put(state,"Element",-3);Put(state,"Expires",8.9);Render(f,canvas,88,9);
        b.MakeTransparent(Color.FromArgb(2,1,4));b.Save("element.png");
       }
       frame.Invoke(f,new object[]{offscreen,false,9.01});Test(!f.Visible,"element expired");
       Put(state,"Expires",16.0);Put(state,"Element",0);frame.Invoke(f,new object[]{offscreen,false,9.01});Test(!f.Visible,"neutral");
       frame.Invoke(f,new object[]{offscreen,true,9.01});Test(f.Visible,"neutral edit preview");
       Put(state,"Element",0);Put(state,"Expires",0.0);
       continue;
      }
      if(key==1){
       var compact=(Rectangle)tick.GetMethod("Compact",B).Invoke(null,new object[]{new Rectangle(1037,978,244,26)});
       Test(compact==new Rectangle(1073,981,208,20),"tick crop migration");
       Test(compact==(Rectangle)tick.GetMethod("Compact",B).Invoke(null,new object[]{compact}),"no repeat crop");
       f.ClientSize=new Size(208,20);
       model.GetMethod("Start",B).Invoke(state,new object[]{0.0});
       model.GetMethod("Advance",B).Invoke(state,new object[]{4.1});
       using(var b=new Bitmap(208,20)){ f.DrawToBitmap(b,f.ClientRectangle); b.Save("tick.png"); }
       continue;
      }
      if(key==0){
       f.ClientSize=new Size(420,260);
       using(var b=new Bitmap(420,260)){
        layout.GetField("editing",B).SetValue(f,true);f.DrawToBitmap(b,f.ClientRectangle);b.Save("layout.png");
       }
       continue;
      }
      if(key==25797){
       f.ClientSize=new Size(244,50);
       Put(state,"LastSpell",3577u);Put(state,"CastLength",2.71);
       foreach(double left in new double[]{.501,.5,.499,.01}){
        Put(state,"CastEnd",left+.01);
        using(var pad=new Bitmap(244,50)){
         f.DrawToBitmap(pad,f.ClientRectangle);
         int good=0;
         for(int px=200;px<237;px++)for(int y=16;y<20;y++){
          var c=pad.GetPixel(px,y);
          if(left<.5?c.G-c.R>110:c.R-c.G>110)good++;
         }
         Test(good>20,"rendered threshold "+left+" colors "+good);
        }
       }
       var icons=(System.Collections.IDictionary)hud.GetField("spells",B).GetValue(f);
       Test(icons.Count==13,"cast icon count");
       using(var sheet=new Bitmap(530,466))
       using(var canvas=Graphics.FromImage(sheet)){
        canvas.Clear(Color.FromArgb(62,58,66));
        int j=0;
        foreach(uint spell in spells){
         Test(spell==25797 || icons.Contains(spell),"loaded "+spell);
         Test(Visible(spell,2.42,1.2)&&!Visible(spell,0,0),"visibility "+spell);
         Put(state,"LastSpell",spell);Put(state,"CastLength",2.42);Put(state,"CastEnd",2.42-.17*j);
         Render(f,canvas,12+260*(j%2),10+64*(j/2));j++;
         Test(!(bool)hud.GetField("paintReported",B).GetValue(f),"cast paint");
        }
        sheet.Save("spells.png");
       }
      }
      if(key!=25797) f.ClientSize=new Size(50,63);
      if(key==7420||key==153){
       Put(state,"ThunderEnd",40.0); Put(state,"GcdEnd",0.0);
       using(var shot=new Bitmap(304,74))using(var canvas=Graphics.FromImage(shot)){
        for(int n=0;n<5;n++){layout.GetField("clock",B).SetValue(f,n*.04);Render(f,canvas,4+60*n,5);}
        shot.Save("proc"+key+".png");
        Test(shot.GetPixel(16,12)!=shot.GetPixel(76,12)||shot.GetPixel(18,12)!=shot.GetPixel(78,12),"moving edge");
       }
       layout.GetField("clock",B).SetValue(f,.01);
      }
      int x=key==25797?12:key==153?280:key==7420?428:354;
      for(int i=0;i<3;i++){
       bool edit=i==2;
       hud.GetField("editing",B).SetValue(f,edit);
       Test(((((CreateParams)prop.GetValue(f,null)).ExStyle&0x20)!=0)==!edit,"edit");
       Put(state,"Mp",i==0?300:0);Put(state,"Charges",i==2?2:1-i);Put(state,"chargeAt",19.0);Put(state,"ThunderEnd",i==0?0.0:5.0);
       Put(state,"LastSpell",i==1?153u:25797u);Put(state,"CastLength",2.42);Put(state,"CastEnd",i==1?.49:1.2);
       Put(state,"GcdEnd",i==0?1.1:0.0);Put(state,"GcdLength",2.42);
       Render(f,g,x,12+i*72);
      }
      if(key!=25797)Stress(f,key,state);
     }
    }
    bmp.Save("hud13.png");
   }
   Console.WriteLine("PASS "+count+" HUD checks");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}

