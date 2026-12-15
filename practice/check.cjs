// Run beside the r1 checkout with typescript 4.9.5 and seedrandom 3.0.5.
const fs=require('fs'), ts=require('typescript'), assert=require('node:assert/strict')
process.chdir(__dirname)
const F='engine'
fs.mkdirSync(F,{recursive:true})
let g, hits, inputs, results=[]
for(const name of fs.readdirSync('r1/src/Game').filter(n=>n.endsWith('.ts'))){
 const source=fs.readFileSync('r1/src/Game/'+name,'utf8')
 const body=ts.transpileModule(source,{compilerOptions:{target:ts.ScriptTarget.ES2022,module:ts.ModuleKind.CommonJS}}).outputText
 fs.writeFileSync(F+'/'+name.replace('.ts','.js'),body.replaceAll('../Controller/Controller','./bridge').replaceAll('../Components/Localization','./bridge'))
}
fs.writeFileSync(F+'/bridge.js','exports.localizeSkillName=x=>x; exports.controller=global.report')
global.report={reportManaTick(){},reportLucidTick(){},reportDotStart(){},reportDotDrop(){},reportDotTick(){},reportWarning(){},reportInterruption(){throw Error('interrupted')},resolvePotency(p){
 p.resolve(g.time)
 hits.push({hit:round(g.time),name:p.sourceSkill,base:p.base,factors:p.modifiers.map(m=>m.factor),potency:round(p.getAmount({tincturePotencyMultiplier:1}))})
}}
const {GameState}=require('./engine/GameState'),{GameConfig}=require('./engine/GameConfig')
const round=x=>+x.toFixed(6), has=x=>g.resources.get(x).availableAmount()
function init(t=1.2){const c=new GameConfig();c.procMode='Never';c.timeTillFirstManaTick=t;g=new GameState(c);hits=[];inputs=[]}
function press(name){
 let s=g.getSkillAvailabilityStatus(name)
 if(s.timeTillAvailable>0)g.tick(s.timeTillAvailable)
 s=g.getSkillAvailabilityStatus(name)
 assert.equal(s.status,'ready',JSON.stringify([name,s.status,g.time,g.getMP(),g.getFireStacks(),g.getIceStacks(),has('Paradox')]))
 const row={time:round(g.time),name,mp:g.getMP(),af:g.getFireStacks(),ui:g.getIceStacks(),cast:s.instantCast?0:round(s.castTime),sc:has('Sharpcast'),tc:has('Thundercloud'),para:has('Paradox')}
 inputs.push(row)
 let ps=[]
 g.useSkill(name,{addBuff(){},addPotency(p){ps.push(p)},getPotencies(){return ps},removeUnresolvedPotencies(){ps=ps.filter(p=>p.hasResolved())},resolveAll(t){ps.forEach(p=>p.resolve(t))}})
 return row
}
function check(title,value,target){assert.deepEqual(value,target,title);results.push({title,value});console.log(title,value)}
init();press('Fire 3');check('1 F4 cast',press('Fire 4').cast,2.8);g.tick(2.31);check('F4 AF3 MP',g.getMP(),6400)
check('2 Despair cast',press('Despair').cast,3);g.tick(2.51);check('Despair MP',g.getMP(),0)
init();press('Fire 3');press('Despair');press('Blizzard 3')
function until(t){assert(t>=g.time);g.tick(t-g.time)}
until(7.90);assert.equal(g.getIceStacks(),3)
let mp=[g.getMP()];for(const t of [10.19,10.21,13.19,13.21]){until(t);mp.push(g.getMP())}
check('3 UI3 MP at 7.90/10.19/10.21/13.19/13.21',mp,[0,0,6200,6200,10000])
for(const [skill,stance] of [['Fire 3',3],['Blizzard 3',-3]]){
 init();press(skill);until(17.999);const state=()=>[g.getFireStacks()-g.getIceStacks(),has('Enochian')]
 let a=state();until(18.001);check('4 '+skill+' capture+14.999/15.001',[a,state()],[[stance,1],[0,0]])}
for(const [skill,buff] of [['Thunder 3','Thundercloud'],['Fire','Firestarter']]){
 for(const sc of [false,true]){
 init(); if(sc)press('Sharpcast');press(skill);g.tick(2.1);check('5 '+skill+' Sharpcast='+sc,[has('Sharpcast'),has(buff)],[0,+sc])}}
const presets=JSON.parse(fs.readFileSync('r1/public/presets/lines/default.txt')).presets
const start=presets.find(p=>p.name.startsWith('Double transpose')).actions.map(a=>a.skillName)
const rotation=['Fire 3','Sharpcast','Thunder 3','Amplifier','Fire 4','Fire 4',...start,'Transpose','Fire 3']
init(1.2);rotation.forEach(press)
g.tick(g.getSkillAvailabilityStatus('Fire 4').timeTillAvailable)
check('1.20s MP phase: F4 and Despair blocked',[g.getMP(),g.getSkillAvailabilityStatus('Fire 4').status,g.getSkillAvailabilityStatus('Despair').status],[700,'not enough MP','requirements not met'])
const failed={inputs,mp:g.getMP(),time:round(g.time)}
init(2.5);rotation.forEach(press);press('Fire 4');press('Despair');g.tick(3.1)
console.table(inputs);console.table(hits)
assert.equal(inputs.filter(a=>a.name==='Transpose').length,2)
assert.equal(inputs.find(a=>a.name==='Paradox').ui,1)
assert.equal(inputs.filter(a=>a.name==='Fire 3')[1].af,1)
assert.equal(g.getMP(),0)
assert.equal(hits.filter(a=>a.name==='Despair').length,2)
check('2.50s MP phase: end',[inputs.at(-1).mp,round(g.time),round(hits.reduce((n,p)=>n+p.potency,0))],[2300,33.24,6910.61])
fs.writeFileSync('run.json',JSON.stringify({results,failed,inputs,hits,duration:round(g.time)},null,2))



