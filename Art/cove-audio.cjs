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
    voice(t,d*.42,f*2.013,v*.17)
    voice(t,d*.27,f*3.97,v*.03)
    voice(t+.048,d,f*1.003,v*.17)
}
function tune(notes,beat=.085,d=.42){
    notes.forEach((f,i)=>bell(i*beat,f,.78,d))
}
function save(name,peak=.22){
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
// Filtered air and damped wooden impacts. Vary timing and resonance per take.
function brush(t,d,g,cut=.12){
    let low=0,base=0
    for(let i=0;i<d*rate;i++){
        low+=cut*(2*rand()-1-low)
        base+=.025*(low-base)
        samples[Math.round(t*rate)+i]+=g*(low-base)*Math.sin(Math.PI*i/(d*rate))**2
    }
}
function wood(t,f,g){
    voice(t,.15,f,g,f*.88,.18,.002)
    voice(t,.083,f*2.37,g*.45,f*2.28,.25,.001)
    voice(t,.052,f*4.12,g*.17,f*4,.36,.001)
    brush(t,.047,g*.96,.24)
}
for(let i=0;i<4;i++){
    for(let count of [1,2]){
        for(let j=0;j<count;j++){
            for(let t of [0,.084,.28,.352]){
                wood(t+rand()*.04+j*.027,250+rand()*152,.33+rand()*.52)
            }
        }
        brush(.34,.44,.85,.07)
        save((count===1?'dice':'double')+i,.16)
    }
    wood(0,152+rand()*46,1)
    wood(.089+rand()*.03,267+rand()*76,.32)
    save('settle'+i,.21)
    brush(0,.15,.8)
    voice(.013,.18,118+i*8,.76,63,.58,.008)
    save('land'+i,.115)
    brush(0,.24,.68,.065)
    voice(0,.2,165+i*11,.38,288+i*9,.12,.02)
    save('hop'+i,.098)
    bell(0,[494,440,523,392][i],.55,.29)
    bell(.041,659,.28,.31)
    save('coin'+i,.115)
}
for(let t=0;t<1;t+=.114+t*.17)wood(t,187+rand()*70,1-t*.58)
save('spin',.116)
brush(0,.34,1,.072); save('dash',.11)
brush(0,.23,1,.31); brush(.04,.68,.65,.19)
voice(0,.31,136,.5,59,.85); save('sizzle',.18)
wood(0,168,1); bell(.062,392,.42); save('result')
wood(0,235,1); save('beep',.14)
wood(0,152,.72); bell(.06,330,.52); bell(.16,494,.4); save('signal')
bell(0,262,.6,.46); bell(.08,392,.32,.38); save('turn',.096)
tune([330,392,494],.12); save('item')
brush(0,.45,1); tune([392,262],.16); save('swap')
brush(0,.5,1); tune([220,294,370],.082); save('magnet')
wood(0,194,1); wood(.116,347,.65); save('arm')
brush(0,.62,1); tune([196,294,392],.1,.64); save('warp')
voice(0,.57,158,1,55,1.3); wood(.05,214,.5); save('trap')
voice(0,.82,120,1,42,1.7); brush(.025,.56,1.3); save('mine',.28)
wood(0,195,1); tune([294,392,494],.13,.53); save('chest')
for(let win of [false,true]){
    const notes=win?[262,330,392,523,494,392,440,523]:[196,294,392,494,587]
    notes.forEach((f,i)=>{
        const t=i*.165
        bell(t,f,.66,.92)
        voice(t,.68,f/2,.45,f/2,0,.026)
    })
    for(let f of (win?[262,330,392]:[196,247,294]))bell((notes.length-1)*.165,f,.36,1.48)
    save(win?'victory':'trophy',.27)
}

// Broadside Bay. Displaced water, two curtains of spray and rising bubbles.
function shipSplash(){
    seed=57211
    samples=new Float64Array(rate*2)
    voice(0,.61,138,.79,27,.56,.013)
    voice(.034,.49,88,.58,41,.25,.016)
    for(let i=0;i<32;i++){
        const t=.015+rand()**2*.72
        brush(t,.08+rand()*.28,.23+(1-t)*.34,.1+rand()*.71)
    }
    brush(0,.37,1.1,.38)
    brush(.12,.64,.85,.18)
    brush(.19,1.48,.5,.075)
    for(let i=0;i<115;i++){
        const t=.19+rand()*1.28, f=280+rand()**2*1860
        voice(t,.02+rand()*.09,f,.19*(1-t/1.6),f*(1.15+rand()*.85),.21,.004)
    }
    save('splash',.43)
}
shipSplash()
// Short pressure wave, crack and low rumble for a hooked mine.
seed=13512
voice(0,.33,176,.83,33,1.9)
voice(.019,1.18,98,1.12,26,.42,.009)
brush(0,.17,1.88,.84)
brush(.04,.58,1.4,.29)
brush(.18,.79,.67,.085)
save('boom',.51)

// Short wet impact with scattered drops. Leave headroom for multi-tile splashes.
seed=5271
for(let take=0;take<4;take++){
    voice(0,.108,290+rand()*80,.68,75,.55,.001)
    brush(0,.061,1.05,.44)
    brush(.014,.104,.55,.21)
    for(let i=0;i<8;i++){
        const f=430+rand()*1250
        voice(.008+i*.011+rand()*.009,.026+rand()*.031,f,.11+rand()*.13,f*1.95,.32,.001)
    }
    save('ink'+take,.17)
}
