 // Run from project root with node Art/cove-audio.cjs. Original mono PCM at 44.1 kHz.
const fs = require('node:fs')
const dir = 'Assets/sounds/cove'
fs.mkdirSync(dir,{recursive:true})
const rate = 44100, tau = Math.PI*2
let samples = new Float64Array(rate*3), seed = 1937
const rand = () => (seed = seed*16807%2147483647)/2147483647
function voice(start, duration, hz, gain, end=hz, noise=0, attack=.003) {
    let air=0
    for(let i=0;i<duration*rate;i++){
        const t=i/rate, u=t/duration
        const phase=tau*t*(hz+(end-hz)*u/2)
        air=.52*air+.48*(rand()*2-1)
        const env=Math.min(1,t/attack)*(1-u)**3
        samples[Math.round(start*rate)+i]+=gain*env*(Math.sin(phase)+noise*air)
    }
}
function bell(t,f,v=1,d=.45){
    voice(t,d,f,v)
    voice(t,d*.42,f*2.013,v*.32)
    voice(t,d*.27,f*3.97,v*.15)
    voice(t+.048,d,f*1.003,v*.17)
}
function tune(notes,beat=.085,d=.42){
    notes.forEach((f,i)=>bell(i*beat,f,.78,d))
}
function save(name,peak=.48){
    let n=samples.length, max=0
    while(n && samples[n-1]===0)n--
    for(let x of samples)max=Math.max(max,Math.abs(x))
    const b=Buffer.alloc(44+2*n)
    b.write('RIFF'); b.writeUInt32LE(36+2*n,4); b.write('WAVEfmt ',8)
    b.writeUInt32LE(16,16); b.writeUInt16LE(1,20); b.writeUInt16LE(1,22)
    b.writeUInt32LE(rate,24); b.writeUInt32LE(rate*2,28)
    b.writeUInt16LE(2,32); b.writeUInt16LE(16,34); b.write('data',36); b.writeUInt32LE(n*2,40)
    for(let i=0;i<n;i++)b.writeInt16LE(Math.round(samples[i]*32767*peak/max),44+2*i)
    fs.writeFileSync(dir+'/'+name+'.wav',b)
    samples.fill(0)
}
for(let dice=1;dice<=2;dice++){
    for(let j=0;j<dice;j++)for(let t=j*.031;t<1.035;t+=.054+.068*t*t+.017*rand()){
        let f=440+rand()*245+j*330
        voice(t,.067,f,.68,f*.67,.85,.0006)
        voice(t+.009,.035,2.4*f,.34,1.9*f,.48,.001)
    }
    save(dice===1?'spin':'double',.37)
}
voice(0,.15,290,1,92,.42); tune([784,1175],.057); save('result')
for(let [i,f] of [392,440,523,494].entries()){
    voice(0,.174,f*.67,1,f*1.7,.08,.012)
    voice(.006,.115,f*1.34,.23,f*3.4)
    save('hop'+i,.21)
    voice(0,.127,192+i*12,1,68,.65,.001)
    voice(.009,.068,f,.46,f*.52,.24)
    save('land'+i,.34)
}
tune([1047,1568],.065,.32); save('coin',.34)
tune([523,659,784,1319]); save('item')
tune([659,880,988],.096,.31); save('shop',.34)
tune([392,523],.112,.34); save('turn',.32)
tune([659,784,988,1319],.12,.62); voice(0,.68,330,.52,660,0,.09); save('heal',.38)
voice(0,.32,380,1,940); voice(.104,.32,940,.89,280); save('swap')
voice(0,.48,200,.62,1200); tune([784,988,1175,1568],.066,.22); save('magnet')
voice(0,.1,420,1,180,.8); bell(.13,1175,.6,.21); save('arm')
for(let f of [262,392,523])voice(0,.66,f,.53,f*3,.16,.13)
bell(.33,1047); save('warp')
voice(0,.57,158,1,32,1.6); voice(.05,.46,300,.5,53,.48); save('trap',.65)
voice(0,.82,120,1,32,2.7); voice(.096,.66,172,.83,41,1.2); save('mine',.74)
tune([392,523,659,784,1047,1319,1568],.093,.74)
for(let [t,f] of [[0,196],[.28,262],[.56,392],[.83,523],[.83,659],[.83,784],[.83,1047]]){
    bell(t,f,.52,1.12)
    voice(t,.68,f/2,.45,f/2,0,.024)
}
for(let i=0;i<9;i++)bell(.78+i*.063,[1568,2093,2637,3136][i%4],.24-i*.019,.49)
save('trophy',.69)
voice(0,.17,254,.78,105,.65)
voice(.07,.18,380,.45,695,.15)
tune([392,587,784],.112,.51)
save('chest',.39)
bell(0,880,.75,.19)
save('beep',.35)
samples=new Float64Array(rate*7)
for(const [i,f] of [392,523,659,784,0,659,784,1047,0,988,880,784,659,784,880,988,1047].entries()){
    if(!f)continue
    let t=i*.245,d=i===16?2:.62
    bell(t,f,.48,d)
    for(let k=1;k<=5;k++)voice(t,d,f*k/2,.8/k,f*k/2,0,.03)
    if(i%2===0)voice(t,.32,130,.65,48,.25)
}
save('victory',.65)
