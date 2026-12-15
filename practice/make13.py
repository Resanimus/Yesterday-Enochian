from pathlib import Path
import os
os.chdir(Path(__file__).parent)
def read(p):return Path(p).read_text(encoding='utf-8-sig')
src=read('check.cjs')
bridge='let g,hits,inputs;const report='+src.split('global.report=')[1].split('function check')[0]
bridge=bridge.replace("require('./engine/","require('./").replace("init(t=1.2)","init(t,s)").replace("c.procMode=","c.spellSpeed=s;c.procMode=").replace("throw Error('interrupted')","throw Error('施法期间条件失效，已停止。')").replace("hit:round(g.time)","hit:g.time").replace('potency:round(p.getAmount({tincturePotencyMultiplier:1}))','potency:p.getAmount({tincturePotencyMultiplier:1})')
bridge=bridge[:bridge.index(" assert.equal(s.status")] + """ if(s.status!=='ready')throw Error('第 '+idx+' 项 '+cn(name)+' 不可用，'+round(g.time)+' 秒时剩余 '+g.getMP()+' MP。'+(s.status==='not enough MP'?'蓝量不足。':'请核对冰火、资源或触发条件。'))
""" +bridge[bridge.index(' const row='):]
bundle=''
for p in [*Path('engine').glob('*.js'),Path('node_modules/seedrandom/seedrandom.js')]:
 k='seedrandom' if p.stem=='seedrandom' else './'+p.stem
 body=read(p).replace('global.report','report')
 if p.stem=='Common':
  marker='SkillName["Thunder3"] = "Thunder 3";'
  assert marker in body
  body=body.replace(marker,marker+' SkillName["Thunder4"] = "Thunder 4";')
 if p.stem=='Skills':
  # Same single-target DoT resource, separate duration and proc potency.
  info=next(line for line in body.splitlines() if 'new SkillInfo(Common_1.SkillName.Thunder3,' in line)
  body=body.replace(info,info+'\n'+info.replace('Thunder3','Thunder4').replace('1.025','34/30'))
  a=body.index('let applyThunderDoT = function')
  b=body.index('// Manaward',a)
  t4=body[a:b].replace('Thunder3','Thunder4').replace('applyThunderDoT','applyT4DoT').replace('addT3Potencies','addT4Potencies')
  t4=t4.replace('overrideTimer(game, 30)','overrideTimer(game, 18)').replace('delay: 30,','delay: 18,').replace('i < 10','i < 6').replace('"/10"','"/6"')
  t4=t4.replace('adjustedDoTPotency(35)','adjustedDoTPotency(20)').replace('p0.base = 400','p0.base = 170').replace('// Thunder 3','// Thunder 4')
  assert 'p0.base = 170' in t4 and 'i < 6' in t4
  body=body[:b]+t4+body[b:]
  # The upstream AoE example assumes every Flare is enhanced.
  for skill,addition in [('HighFire2','if(game.getFireStacks()>0)game.enhancedFlare=true;'),
                         ('Flare','node.getPotencies()[0].base=game.enhancedFlare?280:220;')]:
   marker='game.castSpell({ skillName: Common_1.SkillName.'+skill+', onCapture: (cap) => {'
   assert body.count(marker)==1
   body=body.replace(marker,marker+addition)
  body=body.replace('mana.availableAmount() * 0.66','Math.floor(mana.availableAmount()*66/100)')
 if p.stem=='GameState':
  body=body.replace('skillName === Common_1.SkillName.Thunder3','(skillName === Common_1.SkillName.Thunder3 || skillName === Common_1.SkillName.Thunder4)')
  body=body.replace('this.rng() < 0.1)', 'this.rng() < (p.sourceSkill===Common_1.SkillName.Thunder4?0.03:0.1))')
  for marker in ['loseEnochian() {','else if (rscType === Common_1.ResourceType.UmbralIce) {']:
   assert body.count(marker)==1
   body=body.replace(marker,marker+'this.enhancedFlare=false;')
 bundle+=f'modules["{k}"]=function(module,exports,require){{\n'+body+'\n}\n'
html=read('pps.html').replace('/*LICENSE*/','/*'+read('r1/LICENSE')+'*/').replace('/*BUNDLE*/',bundle).replace('/*HARNESS*/',bridge)
dest=Path('../outputs/BLM658-R13.1/黑魔6.58-PPS.html')
dest.parent.mkdir(parents=True,exist_ok=True)
dest.write_text(html,encoding='utf-8')



