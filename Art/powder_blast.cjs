// Run from the project root with node Art/powder_blast.cjs.
const fs=require('node:fs')
const rate=44100, samples=new Float64Array(Math.round(rate*1.28))
let seed=73411
function noise(){
    seed=(Math.imul(seed,1664525)+1013904223)>>>0
    return seed/2147483648-1
}
const {sin,PI,exp,tanh}=Math
let low=0,mid=0,air=0,thump=0
for(let i=0;i<samples.length;i++){
    const t=i/rate,n=noise()
    low+=.016*(n-low)
    mid+=.105*(n-mid)
    air+=.48*(n-air)
    thump+=.009*(low-thump)
    const crack=(n-air)*exp(-t*96)*1.25+(air-mid)*exp(-t*29)*.87
    const body=sin(2*PI*(45*t+4.4*(1-exp(-t*24))))*exp(-t*10)*.83
    const roll=(low-thump)*6.7*exp(-t*4.8)+(mid-low)*2.1*exp(-t*8)
    samples[i]=(crack+body+roll)*Math.min(1,i/14)
}
for(let j=0;j<20;j++){
    const time=.035+noise()**2*.43
    const start=Math.floor(time*rate)
    for(let i=0;i<1600;i++) samples[start+i]+=.35*noise()*exp(-i/210-time*5)
}
const dry=samples.slice()
for(const [delay,gain] of [[.057,.24],[.093,.16],[.159,.12],[.237,.08]]){
    const shift=Math.round(rate*delay)
    for(let i=shift;i<samples.length;i++)samples[i]+=dry[i-shift]*gain
}
const wav=Buffer.alloc(44+2*samples.length)
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8)
wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(1,22)
wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*2,28);wav.writeUInt16LE(2,32);wav.writeUInt16LE(16,34)
wav.write('data',36);wav.writeUInt32LE(wav.length-44,40)
let dc=0
for(let i=0;i<samples.length;i++){
    const v=tanh(samples[i]*1.4)
    dc+=.003*(v-dc)
    const fade=Math.min(1,(samples.length-i-1)/4200)
    wav.writeInt16LE(Math.round(26400*(v-dc)*fade),44+2*i)
}
fs.writeFileSync('Assets/sounds/cove/powder_blast.wav',wav)
