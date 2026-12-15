const fs=require('fs'),vm=require('vm'),path=require('path')
const html=fs.readFileSync(path.join(__dirname,'../outputs/BLM658-R13.1/黑魔6.58-PPS.html'),'utf8')
const script=html.split('<script>')[1].split('function render(){')[0]
const speed=html.slice(html.indexOf('function speedForGcd('),html.indexOf('function calc(){'))
const ref=vm.runInNewContext(script+speed+`
init(2.5,speedForGcd(2.42))
for(const k of sample.split(' ')){idx++;press(names[k])}
g.tick(34-g.time)
JSON.stringify({inputs,hits},null,2)`,{console})
fs.writeFileSync(path.join(__dirname,'run242.json'),ref)
console.log(JSON.parse(ref).hits.map(a=>[a.hit,a.potency]))




