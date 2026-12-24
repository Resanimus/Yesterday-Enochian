using System;
using System.Numerics;
using System.Collections.Generic;
using Simulant.Simulation.Runtime.PlayerActions;
using static Simulant.Simulation.Runtime.PlayerActions.Virtual658;

class Test {
    static Legacy658 m;
    static Virtual658 v;
    static int checks;
    static void Check(bool ok,string what) {
        if(!ok)throw new Exception(what+" "+m.State+" "+v.Notice+" "+m.Time);
        checks++;
    }
    static void Reset(bool fire=true, double gcd=2.42) {
        m=new Legacy658(2.5){BaseGcd=gcd,ProcMode=0};
        v=new Virtual658(m,fire);
    }
    static void At(double t, bool moved=false,bool active=true) => v.Step(t,moved?Vector2.One:Vector2.Zero,active);
    static void Key(uint id,double at) => v.Press(id,at,at,Vector2.Zero,"test",0);
    static void TestDespair(){
        const uint Despair=16505;
        Reset();Key(Despair,0);
        Check(!v.InstantDespair && m.CastLength>2.8 && m.Mp==10000 && v.Resolved==0,"vanilla Despair cast");
        At(3);Check(m.Mp==0 && v.Resolved==1,"vanilla snapshot");
        Reset(false);v.InstantDespair=true;Key(Despair,0);
        Check(v.Starts==0 && v.Rejected==1 && m.Mp==10000,"still requires fire");
        Reset();v.InstantDespair=true;v.AlignFacing=true;
        Key(Sharp,0);m.Mp=799;Key(Despair,.7);
        Check(v.Rejected==1 && m.Mp==799,"still requires MP");
        m.Mp=800;Key(Despair,.8);
        Check(m.Mp==0 && m.CastLength==0 && v.Resolved==2 && v.TakeTurn() && m.Element==3,"800 and face");
        Check(Math.Abs(m.GcdEnd-3.22)<.001 && v.DrainDamage()==0,"normal GCD and delayed impact");
        At(1.36);Check(v.DrainDamage()>0 && v.DrainDamage()==0,"one impact");
        Reset();v.InstantDespair=true;Key(Triple,0);Key(Swift,.7);
        v.Press(Despair,1,1,Vector2.Zero,"bar1.3",0);
        Check(v.Pending==Despair && m.Mp==10000,"wait in queue");
        At(1.36);Check(v.Pending==0 && v.Fired==1 && m.Mp==0 && m.CastLength==0 && v.SwiftLeft>0 && v.TripleStacks==3,"no proc tax");
        Reset();v.InstantDespair=true;Key(Ley,0);At(.5);Key(Despair,.7);
        Check(m.Mp==0 && Math.Abs(m.GcdLength-2.05)<.001,"field GCD");
        Reset();v.InstantDespair=true;Key(Fire4,0);Check(m.CastLength>2.6,"other spells unchanged");
        Reset();Check(!v.InstantDespair,"per run default");
        Console.WriteLine("PASS Despair toggle, cast, cost, affinity, queue, instant buffs, Ley Lines and impacts");
    }
    static void TestBuffs(){
        Reset();
        foreach(var id in new[]{Triple,Swift,Ward})Check(!v.PlayerBuff(id).NeedsWrite(false,0,0),"empty status");
        Key(Triple,0);
        var buff=v.PlayerBuff(Triple);
        Check(buff.Left==15 && buff.Stacks==3 && v.TripleCharges==1 && buff.NeedsWrite(false,0,0),"triple initial");
        Check(!buff.NeedsWrite(true,3,14.98f),"stable status");
        Key(Triple,.7);
        buff=v.PlayerBuff(Triple);
        Check(v.TripleCharges==0 && buff.Stacks==3 && buff.Left==15 && buff.NeedsWrite(true,3,14.3f),"refresh at full stacks");
        Key(Swift,1.4);
        Check(v.PlayerBuff(Swift).Left==10 && v.PlayerBuff(Swift).Stacks==0,"swift gained");
        Key(Fire4,2.1);
        Check(v.PlayerBuff(Swift).NeedsWrite(true,0,9.3f) && v.PlayerBuff(Swift).Left==0 && v.PlayerBuff(Triple).Stacks==3,"swift consumed first");
        for(int i=0;i<3;i++){
            double t=4.55+2.46*i;Key(Fire4,t);
            buff=v.PlayerBuff(Triple);
            Check(buff.Stacks==2-i && buff.NeedsWrite(true,(ushort)(3-i),(float)(15.7-t)),"stack change");
            Check(i==2?buff.Left==0:Math.Abs(buff.Left-(15.7-t))<.001,"no timer reset");
        }
        Reset(false);Key(Ward,0);Key(Triple,.7);Key(Swift,1.4);Key(Scathe,2.1);
        Check(Math.Abs(v.PlayerBuff(Ward).Left-17.9)<.001 && v.PlayerBuff(Triple).Stacks==3 && v.PlayerBuff(Swift).Left>9,"coexist and native instant");
        At(11.41);Check(v.PlayerBuff(Swift).Left==0 && v.PlayerBuff(Triple).Stacks==3,"swift timeout");
        At(15.71);Check(v.PlayerBuff(Triple).Stacks==0 && v.PlayerBuff(Ward).Left>4,"triple timeout");
        At(20);Check(v.PlayerBuff(Ward).Left==0 && v.PlayerBuff(Ward).NeedsWrite(true,0,.1f),"ward timeout");
        Reset();Key(Ward,0);Key(Triple,.7);Key(Swift,1.4);v.Stop();
        foreach(var id in new[]{Triple,Swift,Ward})Check(v.PlayerBuff(id).Left==0,"stop");
        Console.WriteLine("PASS Triplecast, Swiftcast and Manaward status synchronization");
    }
    static void TestFacingAndLey(){
        Check(Aim(Vector2.Zero,Vector2.Zero)==null && OffsetDegrees(1,null)==0,"same point");
        Check(Aim(Vector2.Zero,Vector2.UnitY)==0,"south");
        Check(Math.Abs(Aim(Vector2.Zero,Vector2.UnitX).Value-Math.PI/2)<.00001,"east");
        Check(Math.Abs(OffsetDegrees(3.13f,-3.13f)-1.328)<.01,"north seam");
        Reset(false);v.AlignFacing=true;Key(Fire4,0);Check(!v.TakeTurn(),"rejected cast");
        Reset();v.AlignFacing=true;Key(Sharp,0);Check(!v.TakeTurn(),"off global");
        Key(Thunder,.26);Check(!v.TakeTurn() && v.Pending==Thunder,"queue admission no turn");
        At(.66);Check(v.TakeTurn()&&!v.TakeTurn(),"queued turn once");
        Check(!v.FacingDue(2.579) && v.FacingDue(2.58),"snapshot time");
        v.FacingOffset=145;At(2.579);Check(m.LastSpell==153 && m.Mp==10000,"early deviation");
        At(2.58);Check(m.LastSpell==0 && m.Mp==10000 && m.Sharp && !m.ThunderProc &&
            m.GcdEnd==0 && v.Resolved==1 && v.Notice.Contains("面向"),"interrupt without spending proc");
        Check(v.DrainDamage()==0 && !v.HasTargetEffect(3.7),"no damage or dot");
        Key(Thunder,2.6);Check(v.TakeTurn(),"immediate retry");
        v.FacingOffset=90;At(4.52);Check(m.Mp==9600 && m.ThunderProc && !v.FacingDue(4.6),"inclusive edge");
        v.FacingOffset=180;At(4.7,true);Check(v.Resolved==2,"free to turn in slide window");
        Reset(false);v.AlignFacing=true;Key(Scathe,0);
        Check(v.TakeTurn() && !v.FacingDue(0) && v.Resolved==1,"instant turn");
        Reset(false);v.AlignFacing=true;m.Element=-3;Key(16506,0);
        Check(!v.TakeTurn(),"self GCD");
        Reset();v.AlignFacing=true;v.FacingLimit=180;Key(Thunder,0);v.FacingOffset=180;
        Check(v.TakeTurn() && !v.FacingDue(1.92),"auto only");At(2);Check(v.Resolved==1,"no interruption");
        Reset();Key(Thunder,0);v.FacingOffset=180;At(2);
        Check(!v.TakeTurn() && v.Resolved==1,"switch off");
        Reset();v.AlignFacing=true;v.FacingLimit=45;
        v.Press(Thunder,0,0,Vector2.Zero,"bar1.1",0);
        Check(v.TakeTurn(),"native key");v.FacingOffset=46;At(1.94);
        Check(m.Mp==10000 && m.GcdEnd==0 && v.Resolved==0,"late snapshot exact custom threshold");
        Reset(false);Key(Ley,0);At(.48);Check(!v.LeyBuff && v.LeyStatusLeft==0,"no early statuses");
        At(.49);Check(v.LeyStatusLeft==30 && v.LeyBuff && v.GcdNow==2.05,"both statuses");
        v.Step(1,new Vector2(3,0),true);Check(v.LeyBuff,"inside at edge");
        v.Step(1.1,new Vector2(3.01f,0),true);
        Check(!v.LeyBuff && Math.Abs(v.LeyStatusLeft-29.39)<.0001 && v.GcdNow==2.42,"timer without buff");
        At(2);Check(v.LeyBuff && Math.Abs(v.LeyStatusLeft-28.49)<.0001,"return keeps expiry");
        At(30.49);Check(!v.LeyBuff && v.LeyStatusLeft==0,"expiry");
        Reset();Key(Ley,0);At(.5);v.Stop();Check(!v.LeyBuff && v.LeyStatusLeft==0,"stop clears");
        Console.WriteLine("PASS facing, slide window, no-cost interrupts and both Ley Lines indicators");
    }
    static void TestPlayback(){
        var log=new List<string>();
        void Init(bool fire=true){
            log.Clear(); Reset(fire);
            v.Visuals=new TrialVisuals((p,n,id,due)=>log.Add(p+"-"+id),id=>.5,Console.WriteLine);
        }
        void Pump(double t,bool move=false,bool focus=true){
            At(t,move,focus);v.Visuals.Pump(t,focus);
        }
        string Events()=>string.Join(",",log);
        Init();v.AlignFacing=true;Key(Thunder,0);Pump(0);Pump(.8);v.FacingOffset=180;Pump(1.92);Pump(3);
        Check(Events()=="Intro-153,Loop-153,Cancel-153" && m.Mp==10000,"facing cancels visuals and impact");
        Init();
        Key(Sharp,0);Pump(0); Key(Thunder,.25); Pump(.5);
        Check(Events()=="Release-3574","no animation on queue");
        Pump(.66);Pump(1.17);Pump(2.58);
        Check(Events()=="Release-3574,Intro-153,Loop-153"&&m.Mp==9600,"wait until end");
        Key(Fire4,2.78);Pump(3.079);Check(log.Count==3,"no early release");
        Pump(3.081,true);Pump(3.14);Pump(3.7);Pump(5.36);Pump(5.851);
        Check(Events()=="Release-3574,Intro-153,Loop-153,Release-153,Intro-3577,Loop-3577,Release-3577","chain order");
        Key(Thunder,5.92);Pump(5.92);Pump(6.1);
        Check(log.Count==8&&log[7]=="Release-153"&&m.Mp==8000&&v.Fired==2,"instant");
        Init(false);Key(Fire4,0);Pump(0);Check(log.Count==0,"no fire");
        Key(Fire3,.1);Pump(.1);Pump(.75);Pump(.85,true);Pump(4);
        Check(Events()=="Intro-152,Loop-152,Cancel-152"&&m.Mp==10000,"movement");
        Init();Key(Thunder,0);Pump(0);Pump(1,false,false);Pump(3);Check(Events()=="Intro-153,Cancel-153","focus loss");
        Init();Key(Thunder,0);Pump(0);Pump(2);Pump(2.2,false,false);Pump(2.43);
        Check(Events()=="Intro-153,Loop-153,Cancel-153"&&m.Mp==9600,"focus after commit");
        Init();Key(Fire4,0);Pump(0);v.Visuals.Stop(.1);v.Stop();Pump(4);
        Check(Events()=="Intro-3577,Cancel-3577","stop once");
        Init();Key(Sharp,0);Pump(0);Key(Fire4,14.91);Pump(14.91);Pump(15.6);Pump(17.13);Pump(18);
        Check(log[log.Count-1]=="Cancel-3577"&&m.Mp==10000,"failed snapshot");
        Init();Key(Thunder,0);Pump(0);Pump(2.65);
        Check(Events()=="Intro-153,Cancel-153"&&m.Mp==9600,"late visual dropped");
        Init();Key(Thunder,0);Pump(0);Pump(1);Key(Fire4,2.25);Pump(2.49);
        Check(Events()=="Intro-153,Loop-153,Release-153,Intro-3577","release before next");
        int errors=0;
        Init();v.Visuals=new TrialVisuals((p,n,id,t)=>throw new Exception("mock"),id=>.5,s=>errors++);
        Key(Sharp,0);Pump(0);Key(Thunder,.2);Pump(.66);Pump(1.2);Pump(2.58);Key(Fire4,2.7);
        Pump(3.09);Pump(3.14);Pump(4);Pump(5.36);Pump(5.86);
        Check(errors==7&&m.Mp==8000&&v.Fired==2&&v.Resolved==3&&m.ThunderProc,"broken playback independent");
        Console.WriteLine("PASS visual ordering, interrupt, focus, expiry, stale, stop and exception isolation");
    }
    static void TestPose(){
        int slot=0,leases=0,clears=0,checksRead=0,errors=0;
        long generation=0;
        var seq=new List<string>();
        bool busy=false;
        void Init(){
            Reset();slot=leases=clears=checksRead=errors=0;busy=false;seq.Clear();
            var pose=new TrialPose(id=>{
                if(busy||slot!=0)return 0;
                slot=id; leases++;return ++generation;
            },(track,ver,release)=>{
                if(slot!=track||ver!=generation)return false;
                if(release){slot=0;clears++;}else checksRead++;
                return true;
            },s=>{if(s.Contains("failed"))errors++;});
            v.Visuals=new TrialVisuals((p,n,id,due)=>{
                if(p==TrialVisuals.Phase.Loop)
                    pose.Hold(n,(ushort)(id==Fire4?95:107),due);
                seq.Add(p+"/"+slot);
            },id=>.60,s=>errors++){Pose=pose};
        }
        void Pump(double t,bool moved=false,bool focused=true){
            At(t,moved,focused);v.Visuals.Pump(t,focused);
        }
        foreach(uint id in new uint[]{Thunder,Fire3,Fire4}){
            Init();Key(id,0);Pump(0);double end=m.CastEnd;
            Pump(.5999);Check(slot==0,"intro untouched");
            Pump(.60);int expected=id==Fire4?95:107;
            Check(slot==expected,"loop installed");
            for(double t=.61;t<end;t+=.01){Pump(t);Check(slot==expected&&leases==1,"sustained");}
            Pump(end+.001,true);
            Check(slot==0&&clears==1&&checksRead==1&&seq[2]=="Release/0"&&errors==0,"release before throw");
            v.Visuals.Stop(end+.05);Check(clears==1,"stop idempotent");
        }
        Init();Key(Thunder,0);Pump(0);Pump(1.01);Pump(1.2,true);
        Check(clears==1&&slot==0&&m.Mp==10000&&seq[2]=="Cancel/0","movement");
        Init();Key(Thunder,0);Pump(0);Pump(1.01);Pump(1.5,false,false);
        Check(clears==1&&slot==0,"focus cleanup");
        Init();Key(Fire3,0);Pump(0);Pump(1.05);v.Visuals.Stop(1.1);
        Check(clears==1&&slot==0,"reset cleanup");
        Init();Key(Fire3,0);Pump(0);Pump(1.05);slot=77;Pump(3.4);
        Check(clears==0&&slot==77,"does not clear unrelated pose");
        Init();Key(Fire4,0);Pump(0);Pump(1.01);generation++;Pump(2.72);
        Check(clears==0&&slot==95,"does not clear replacement of same track");
        Init();busy=true;Key(Fire4,0);Pump(0);Pump(1.01);Pump(2.72);
        Check(leases==0&&clears==0&&m.Mp==8400,"busy actor");
        Init();Key(Sharp,0);Pump(0);Key(Thunder,.3);Pump(.66);Pump(1.7);Key(Fire4,2.8);Pump(3.15);
        Check(string.Join(",",seq)=="Release/0,Intro/0,Loop/107,Release/0,Intro/0","handoff");
        Pump(4.2);Pump(5.4,true);Check(slot==95&&m.Mp==8000,"slide keeps pose");
        Pump(5.87);Key(Thunder,6);Pump(6);
        Check(clears==2&&leases==2&&v.Fired==2&&m.Mp==8000&&slot==0,"instant has no pose");
        Console.WriteLine("PASS 0.60s transition and 95/107 held through snapshot, release, slide, interrupt, reset, focus, ownership, instant and queue");
    }
    static void TestAll(){
        var unique=new HashSet<uint>();
        foreach(uint id in Slots){
            Reset(false);Check(unique.Add(id)&&Name(id)!="—","catalog "+id);
            if(id==Fire4||id==16505||id==162||id==149||id==25796)m.Element=3;
            if(id==159||id==3576||id==16506)m.Element=-3;
            if(id==25797){m.Paradox=true;m.Element=3;}
            if(id==16507||id==7422)m.Poly=1;
            if(id==7419)v.LeyStart=0;
            if(id==155)v.PartyPoint=Vector2.One;
            m.Expires=15;
            Key(id,0);At(5);
            Check(v.Resolved==1 && v.Rejected==0,"execute "+id);
            bool active=v.BarTimer(id,out var elapsed,out var per);
            Check(active==(!Gcd(id)&&id!=Sharp&&Total(id)>5),"mirror eligibility "+id);
            if(active) Check(Math.Abs(elapsed-(id==Triple?65:5))<.001 && per==Total(id),"mirror value "+id);
        }
        Check(unique.Count==32,"all");
        Reset(false);Key(154,0);At(3.4);Key(3576,3.45);At(3.55);At(5.6);
        Check(m.Element==-3&&m.Hearts==3,"ice hearts");
        Key(149,5.8);At(6.04);Check(m.Element==1&&m.Paradox,"transpose");
        Key(141,6.4);At(6.71);Check(v.LastId==25797&&m.CastLength==2.42,"fire paradox");
        At(9.3);Check(!m.Paradox&&m.Element==2,"spent");
        Reset();Key(Triple,0);Key(Triple,.3);At(.66);Check(v.TripleCharges==0&&v.TripleStacks==3,"overwrite");
        Key(Swift,1.4);Key(Fire4,2.1);Check(v.TripleStacks==3&&v.SwiftLeft==0&&v.Resolved==4,"swift first");
        Key(Fire4,4.55);Check(v.TripleStacks==2&&m.CastLength==0,"triple");
        At(60);Check(v.TripleCharges==1,"charge1");At(120);Check(v.TripleCharges==2,"charge2");
        Reset();Key(Ley,0);At(.48);Check(!v.InLey,"field delay");At(.5);
        Check(v.InLey&&v.GcdNow==2.05,"field gcd");
        Key(Fire4,.67);Check(Math.Abs(m.CastLength-2.30)<.001,"field haste");At(3.1);
        v.Step(3.2,new Vector2(6,0),true);Check(!v.InLey,"leave");
        v.Press(Return,3.25,3.25,new Vector2(6,0), "test",0);Check(v.MoveTo==Vector2.Zero,"return");
        At(31);Check(!v.LeyActive&&v.Cd(Ley)>88,"one ley");
        Reset();Key(Sharp,0);Key(7420,.7);At(3.2);Check(m.ThunderProc,"t4 proc");
        Key(Triple,3.25);Key(Thunder,4);Check(v.TripleStacks==3&&!m.ThunderProc,"proc first");
        Reset(false);Key(Ward,0);Check(!m.Sharp&&v.Buff(Ward)>0,"ward");
        Key(Scathe,.7);Check(m.Mp==9200&&!m.ThunderProc,"scathe");
        Reset(false);Key(Sleep,0);At(2);Check(!m.ThunderProc&&m.Mp==9200&&v.Buff(Sleep)>0,"sleep");
        Check(FromBar(36986)==153&&FromBar(36987)==7420&&FromBar(144)==153&&FromBar(7447)==7420&&FromBar(157)==157&&FromBar(36989)==0,"upgrades");
        Console.WriteLine("PASS all 32 slots, GCD, charge, proc, Ley Lines, paradox and role actions");
    }
    static void TestBars(){
        void Bar(uint id,double at)=>v.Press(id,at,at,Vector2.Zero,"bar1.1",0);
        for(int mask=0;mask<4;mask++)foreach(int el in new[]{-3,-2,-1,0,1,2,3})
        foreach(uint id in new uint[]{3576,3577,159,162}){
            Reset(false);m.Element=el;m.Expires=15;
            v.SwapIV=(mask&1)!=0;v.SwapArea=(mask&2)!=0;
            uint expected=id;
            if(el!=0 && id>1000 && v.SwapIV)expected=el>0?3577u:3576u;
            if(el!=0 && id<1000 && v.SwapArea)expected=el>0?162u:159u;
            bool usable=el!=0 && ((expected==3577||expected==162)==(el>0));
            Bar(id,0);At(5);
            Check(usable?v.LastId==expected&&v.Resolved==1:v.Rejected==1&&v.Starts==0,"bar pair "+mask+"/"+el+"/"+id);
        }
        Reset(false); Key(154,0);At(3.42);Bar(3577,3.6);At(6.1);
        Check(v.LastId==3576 && m.Hearts==3 && m.Element==-3,"bar1.1 ice IV");
        Key(3577,6.3);Check(v.Rejected==1,"panel stays literal");
        Reset(false); Key(154,0);At(3.42);Key(149,3.6);Bar(159,4.0);
        Check(v.PendingDisplay==162,"area queue display");At(4.26);
        Check(v.LastId==162 && v.Fired==1,"area queue fire");
        Reset(false); Key(154,0);At(3.42);Key(152,3.6);Bar(3576,5.8);At(6.03);
        Check(v.Fired==1&&v.LastId==3577,"ice to fire dequeue");
        Reset(false);Key(Triple,0);Key(Triple,.7);At(11);
        Check(v.BarTimer(Triple,out var elapsed,out var per)&&elapsed==11&&per==60,"triple second");
        At(61);Check(v.BarTimer(Triple,out elapsed,out per)&&elapsed==61,"triple first recharge");
        At(120);Check(!v.BarTimer(Triple,out _,out _),"triple full");
        Reset();Key(25796,0);Key(158,.8);At(16);
        Check(v.BarTimer(25796,out elapsed,out per)&&per==120&&elapsed==16,"amplifier");
        Check(v.BarTimer(158,out elapsed,out per)&&per==120&&Math.Abs(elapsed-15.2)<.001,"manafont");
        Bar(158,57.6);Check(v.BarTimer(158,out elapsed,out per)&&Math.Abs(elapsed-56.8)<.001,"rejected use preserves timer");
        At(121);Check(!v.BarTimer(158,out _,out _)&&!v.BarTimer(25796,out _,out _),"expiry");
        Console.WriteLine("PASS native keys, both pairs, all states, both switches, queue and cooldowns");
    }
    static void TestWeapon(){
        foreach(bool original in new[]{true,false}){
            bool drawn=original,valid=true;
            int changes=0;
            Reset(false);
            v.Visuals=new TrialVisuals((p,n,id,due)=>{},id=>.6,Console.WriteLine){
                Weapon=new TrialWeapon(()=>valid,()=>drawn,value=>{drawn=value;changes++;},Console.WriteLine)};
            void Pump(double t,bool focus=true){At(t,false,focus);v.Visuals.Pump(t,focus);}
            Pump(0);Check(changes==0,"no weapon at rest");
            Key(152,.1);Pump(.1);Check(drawn,"draw intro");Pump(.71);Pump(3.5);
            Check(drawn&&changes==(original?0:1),"no idle on release");
            drawn=false;Pump(3.9,false);Check(!drawn,"unfocused");
            Pump(4);Check(drawn,"restore unsheathed after release");
            v.Visuals.Stop(5);Check(drawn==original,"restore original");
        }
        bool live=true,weapon=false;
        var guard=new TrialWeapon(()=>live,()=>weapon,b=>weapon=b,Console.WriteLine);
        guard.Ensure(0,true);live=false;guard.Stop();Check(weapon,"no changes across zones");
        Console.WriteLine("PASS stance at start, release, refocus and stop");
    }
    static void TestDisplay(){
        Reset(false);
        Check(!v.BarGcd(out _,out _,out _) && !v.BarReady(Fire4) && v.BarReady(152) && v.BarReady(36986),"neutral tint");
        Key(152,0); At(.12);
        Check(v.BarGcd(out uint id,out double age,out double total) && id==152 &&
            Math.Abs(age-.12)<.00001 && total==2.42 && v.BarReady(154),"cast begins clock without darkening all spells");
        At(1,true); Check(!v.BarGcd(out _,out _,out _),"cancel stops clock");
        Reset(false);Key(154,0);At(2.5);
        Check(!v.BarGcd(out _,out _,out _) && m.CastEnd>m.Time,"GCD expires while long cast continues");
        At(3.6);Check(v.BarReady(3577)&&v.BarReady(162)&&!v.BarReady(16505),"ice shared slots");
        v.SwapIV=false;v.SwapArea=false;Check(!v.BarReady(3577)&&!v.BarReady(162)&&v.BarReady(3576)&&v.BarReady(159),"separate slots");
        Reset();Key(Ley,0);At(.6);
        Check(!v.BarReady(Ley)&&!v.BarReady(36988)&&v.BarReady(7419)&&!v.BarGcd(out _,out _,out _),"ability only");
        Key(Fire4,.7);At(1.1);
        Check(v.BarGcd(out id,out age,out total)&&total==2.05&&Math.Abs(age-.4)<.000001,"haste");
        v.NativeDisplay=false;Check(!v.BarGcd(out _,out _,out _),"disable");
        Reset(false);Key(Triple,0);Check(v.BarReady(Triple),"one charge");Key(Triple,.7);
        Check(!v.BarReady(Triple),"both spent");Key(152,1.4);At(1.45);
        Check(v.BarGcd(out id,out age,out total)&&id==152&&total==2.42&&m.CastLength==0,"instant clock");
        Key(25796,2.1);At(2.3);
        Check(v.BarGcd(out id,out age,out total)&&id==152&&Math.Abs(age-.9)<.0001&&!v.BarReady(25796),"weave preserves GCD");
        m.Mp=0;Check(!v.BarReady(36986),"no mp");m.ThunderEnd=20;Check(v.BarReady(36986),"free proc");
        var frame=new byte[2+Virtual658.TintCount*3];v.WriteTints(frame);
        var ids=new HashSet<uint>();
        for(int i=2;i<frame.Length;i+=3){
            uint action=BitConverter.ToUInt16(frame,i);
            Check(ids.Add(action)&&action!=Sharp&&FromBar(action)!=0&&frame[i+2]==(v.BarReady(action)?1:0),"wire tint");
        }
        Check(frame[0]==2&&frame[1]==38&&ids.Count==38,"covered display keys");
        Console.WriteLine("PASS GCD, long and instant casts, weave, haste, charge, proc, cancellation, aliases and tint packet");
    }
    static void Main() {
        TestDisplay();
        TestBars();
        TestWeapon();
        TestAll();
        TestPose();
        TestPlayback();
        Reset();
        m.Trace=Console.WriteLine;
        Key(Sharp,0); Check(m.Sharp&&m.Charges==1&&m.Element==3,"sharp");
        Key(Thunder,.1599); Check(v.Pending==0,"early");
        Key(Thunder,.16); Check(v.Pending==Thunder,"boundary");
        Key(Thunder,.20); Key(Fire4,.22); Check(v.Pending==Thunder&&v.Queued==1,"single slot");
        At(.66); Check(m.LastSpell==Thunder&&m.CastLength==2.42&&m.Mp==10000,"normal t3");
        At(2.57999); Check(m.Sharp&&!m.ThunderProc,"before capture");
        At(2.58); Check(!m.Sharp&&m.ThunderProc&&m.Mp==9600,"cloud");
        Key(Fire4,2.63999); Check(v.Pending==0,"tax");
        Key(Fire4,2.64); Check(v.Pending==Fire4,"queue fire4");
        At(3.14); Check(m.LastSpell==Fire4&&Math.Abs(m.CastLength-2.71)<1e-7,"fire4");
        At(5.36); Check(m.Mp==8000&&v.Resolved==3&&v.Fired==2&&v.Blocked==0,"sequence");
        At(5.91); Key(Thunder,5.92); Check(m.Mp==8000&&!m.ThunderProc&&m.CastLength==0,"proc free");
        At(8); Check(m.Pps>0&&v.DrainDamage()>0&&v.DrainDamage()==0,"nonduplicate impacts");
        for (int tier=188;tier<=250;tier++){
            double g=tier/100.0;
            foreach (int lead in new[]{0,1,50,120,249,360,499,500,501,700}){
                Reset(true,g);
                Key(Sharp,0);
                Key(Thunder,.66-lead/1000d);
                At(.66);
                Check((v.Starts==2)==(lead<=500),"queue boundary "+tier+" "+lead);
                if(lead>500)continue;
                Key(Fire4,.66+g+.06-lead/1000d);
                At(.66+g+.06);
                Check(v.Starts==3&&v.LastId==Fire4&&m.ThunderProc,"queued cast");
                At(.66+g+.06+3);
                Check(m.Mp==8000&&v.Resolved==3,"full combo");
            }
        }
        Reset(false);
        Key(Fire4,0);Check(v.Starts==0&&m.Element==0,"neutral");
        Key(Fire3,.1);At(3.55);Check(m.Element==3&&m.Mp==8000,"manual fire3");
        Key(Sharp,3.6);Key(Thunder,4);At(4.26);Key(Fire4,6.46);At(6.74);At(9.5);
        Check(v.Resolved==4&&m.Mp==6000&&m.ThunderProc,"neutral combo");
        Reset();Key(Sharp,0);Key(Sharp,.2);At(.66);Key(Sharp,1);
        Check(m.Charges==0&&v.Starts==2,"serial recharge");At(30);Check(m.Charges==1,"recharge");At(60);Check(m.Charges==2,"recharge2");
        Reset();Key(Thunder,0);At(1.919,true);Check(m.LastSpell==0&&m.Mp==10000,"moving interrupt");
        Reset();Key(Thunder,0);At(1.921,true);Check(m.Mp==9600,"slide");
        Reset();Key(Sharp,0);Key(Thunder,.3);At(.4,false,false);At(1);Check(v.Starts==1&&v.Pending==0,"lost focus");
        Reset();Key(Sharp,0);Key(Thunder,.3);At(1.7);Check(v.Starts==1&&v.Dropped==1,"stale");
        Reset();Key(Sharp,0);Key(Thunder,.3);v.Stop();At(1);Key(Fire4,2);Check(v.Starts==1&&v.Pending==0,"stop");
        Reset();Key(Sharp,0);Key(Thunder,.3);At(.665);Check(Math.Abs(v.LateMs-5)<1e-6&&v.WaitMs>359,"separate wait");
        Reset();foreach(uint unsupported in new uint[]{0,36989,8888})Key(unsupported,.01);Check(v.Starts==0,"unrecognized excluded");
        Reset();Key(Sharp,0);At(14.9);Key(Fire4,14.91);At(17.9);Check(m.Mp==10000&&v.Resolved==1,"expiry");
        Reset();Key(Sharp,0);m.Mp=400;Key(Thunder,.66);At(3.2);Check(m.Mp==0&&m.ThunderProc,"below 800");Key(Thunder,3.3);Check(m.Mp==0&&!m.ThunderProc,"zero mana");
        Reset(false);
        var packet=new byte[2+Virtual658.TintCount*3];
        Check(!v.HasTargetEffect(0),"no target effects");
        m.Resolve(153);At(1.024);Check(m.DotAction==0 && !v.HasTargetEffect(1.024),"pending dot");
        At(1.026);Check(m.DotAction==153 && v.TargetLeft(153,1.026)>29.99,"Thunder III landed");
        m.ThunderEnd=40;v.WriteTints(packet);
        Check(packet[0]==2,"old bridge");
        v.WriteTints(packet,true);Check(packet[0]==3,"cloud starts");
        m.Resolve(7420);v.WriteTints(packet,true);Check(packet[0]==2,"cloud consumed");
        At(1.026+Legacy658.T4Delay-.001);Check(m.DotAction==153 && v.TargetLeft(7420,m.Time)==0,"keep old dot");
        At(1.026+Legacy658.T4Delay+.001);
        Check(m.DotAction==7420 && v.TargetLeft(153,m.Time)==0 && v.TargetLeft(7420,m.Time)>17.99,"Thunder IV landed");
        At(21);Check(!v.HasTargetEffect(21) && v.TargetLeft(7420,21)==0,"DoT expires");
        Reset(false);m.ThunderEnd=1;At(1);v.WriteTints(packet,true);Check(packet[0]==2,"cloud expires");
        Key(7560,1.1);Key(25880,1.8);At(5);
        Check(v.TargetLeft(7560,5)>6 && v.TargetLeft(25880,5)>28,"addle and sleep");
        At(11.11);Check(v.TargetLeft(7560,m.Time)==0 && v.HasTargetEffect(m.Time),"only sleep");
        At(36);Check(!v.HasTargetEffect(36),"auto hide");
        TestFacingAndLey();
        TestBuffs();
        TestDespair();
        Console.WriteLine("PASS "+checks+" standalone checks");
    }
}
