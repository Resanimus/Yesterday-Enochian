using System;
using System.Reflection;
using Simulant.Game.Data;
class Map142 {
 static void Main(string[] args){
  var type=typeof(GameDataService).Assembly.GetType("Simulant.Content.Training.EwTrialPlayback",true);
  using(var data=new GameDataService(args[0])){
   int mapped=0, tracks=0;
   Action<string> log=msg=>{
    Console.WriteLine(msg);
    if(msg.StartsWith("V142 map ") && msg.Contains("effect=True"))mapped++;
    if(msg.StartsWith("V142 track "))tracks++;
   };
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   var obj=Activator.CreateInstance(type,flags,null,new object[]{data,true,true,true,log,.60,false},null);
   if(mapped!=32||tracks<60)throw new Exception("Missing presentation data");
   for(int flags2=0;flags2<8;flags2++){
     bool motion=(flags2&1)!=0, fx=(flags2&2)!=0, extra=(flags2&4)!=0;
     bool raised=false,thunder=false,fire3=false;
     Action<string> inspect=s=>{
       if(s.Contains("map id=3577 intro=94 loop=95 end=3895"))raised=true;
       if(s.Contains("map id=153 intro=106 loop=107 end=484"))thunder=true;
       if(s.Contains("map id=152 intro=106 loop=107 end=483"))fire3=true;
     };
     double entry=extra?.48:.60;
     obj=Activator.CreateInstance(type,flags,null,new object[]{data,motion,fx,false,inspect,entry,extra},null);
     if(!raised||!thunder||!fire3)throw new Exception("Wrong pose");
     foreach(uint id in new uint[]{153,152,3577,3574}){
       if(id!=3574 && (double)type.GetMethod("Intro",flags).Invoke(obj,new object[]{id})!=entry)throw new Exception("Loop timing");
       foreach(bool sent in new[]{false,true}){
         if(sent&&!fx)continue;
         bool replay=(bool)type.GetMethod("ReplayEnd",flags).Invoke(obj,new object[]{id,sent});
         if(replay!=(motion&&(!sent||extra||id!=3577)))throw new Exception("Wrong replay decision");
       }
     }
   }
   Console.WriteLine("PASS raised Fire IV, leaning Fire III and Thunder III, transition override, target-only release, compare, failed target fallback, other releases");
   Console.WriteLine("PASS resources for "+mapped+" spells and abilities");
  }
 }
}
