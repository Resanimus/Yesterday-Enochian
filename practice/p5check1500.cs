using System;
using System.Reflection;
using System.Linq;
using Simulant.Simulation;
using Simulant.Simulation.Timeline;
using System.Globalization;
class P5Check {
 const BindingFlags B=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static Assembly dll=typeof(SimTimeline).Assembly;
 static string[] Build(string name,int seed){
  string ns="Simulant.Content.U7a.Presets.";
  var root=dll.GetType(ns+"P5完整",true);
  var p=dll.GetType(ns+name,true);
  var preset=Activator.CreateInstance(p);
  // Build the timeline with a real scene, without invoking any actor or host callbacks.
  var sceneType=dll.GetType("Simulant.Content.U7a.Scene",true);
  var scene=Activator.CreateInstance(sceneType,B,null,new object[]{null,null},null);
  root.BaseType.BaseType.GetProperty("Scene",B).SetValue(preset,scene,null);
  p.GetProperty("ClearEnding",B).SetValue(preset,seed%2==0,null);
  var cfg=Activator.CreateInstance(dll.GetType("Simulant.Configuration",true));
  typeof(SimPresetBase).GetProperty("Random",B).SetValue(preset,new Random(seed),null);
  p.GetProperty("PlayerSlot",B).SetValue(preset,Role8.D4,null);
  var tower=dll.GetType(ns+"P52复乐园",true).GetMethod("ConfiguredAssignment",B).Invoke(null,new[]{cfg});
  var polar=dll.GetType(ns+"P53星灵之剑",true).GetMethod("ConfiguredOrder",B).Invoke(null,new[]{cfg});
  root.GetField("_towerAssignment",B).SetValue(preset,tower);
  root.GetField("_polarizingOrder",B).SetValue(preset,polar);
  var tl=p.GetMethod("BuildExercise",B).Invoke(preset,null);
  var nodes=(Array)typeof(SimTimeline).GetMethod("Snapshot",B).Invoke(tl,null);
  return nodes.Cast<object>().Select(n=>Convert.ToString(n.GetType().GetField("Seconds",B).GetValue(n),CultureInfo.InvariantCulture)+"/"+n.GetType().GetField("Name",B).GetValue(n)).ToArray();
 }
 static int Main(string[] args){
  try{
   using(var data=new Simulant.Game.Data.GameDataService(args[0])){
   data.GetType().GetMethod("Activate",B).Invoke(data,null);
   foreach(int seed in new[]{0,43,658,2027}){
    var a=Build("P5完整",seed);var b=Build("P5黑魔658",seed);
    if(a.Length<100 || !a.SequenceEqual(b))throw new Exception("Timeline changed");
    Console.WriteLine("PASS P5 timeline seed="+seed+" entries="+b.Length+" original event times and labels retained");
   }}return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
