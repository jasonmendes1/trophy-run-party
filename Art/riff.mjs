import fs from 'node:fs';

// Render the chart into a mono PCM track. No samples or external dependencies.
const chart=fs.readFileSync('Code/RiffTide.cs','utf8').split('string[] Bars = {')[1].split('};')[0];
const bars=[...chart.matchAll(/"([1-5. -]+)"/g)].map(m=>m[1].split(' '));
if(bars.length!==16 || bars.some(b=>b.length!==8)) throw Error('Expected sixteen 4/4 bars');
const steps=bars.flat(), rate=44100, mix=new Float32Array(rate*35);
const {sin,exp,tanh,PI}=Math, tau=2*PI;
let seed=72;
function noise(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/2147483648-1}
function add(start,duration,sample){
    const base=Math.round(rate*start);
    for(let i=0;i<duration*rate && base+i<mix.length;i++){
        const t=i/rate;
        mix[base+i]+=sample(t)*Math.min(1,t*900,(duration-t)*55);
    }
}
function guitar(start,hz,len,vol){
    let low=0;
    add(start,len,t=>{
        const x=tau*hz*t+.033*sin(tau*5*t);
        const pluck=sin(x)+.48*sin(x*2.002)+.36*sin(3*x)+.21*sin(4.01*x)+.08*noise()*exp(-60*t);
        const amp=tanh(3.2*pluck*exp(-2*t));
        low+=.35*(amp-low);
        return vol*low*exp(-1.3*t);
    });
}
const roots=[82.41,82.41,98,110,82.41,82.41,110,123.47,98,110,82.41,123.47,98,110,123.47,82.41];
for(let i=-8;i<128;i++){
    const at=2+i*.25, beat=i%8, root=roots[i>>3];
    if(i<0 && i%2)continue;
    let last=0;
    add(at,i%32===0?.68:.12,t=>{
        const n=noise(), hi=n-last;last=n;
        return hi*(i<0?.21:.12)*exp(-(i%32===0?6:34)*t);
    });
    if(i<0)continue;
    if(beat%4===0 || beat===3 || (beat===7 && i<120))
        add(at,.31,t=>.84*sin(tau*(51*t+2.55*(1-exp(-46*t))))*exp(-13*t));
    if(beat%4===2 || (i===94 || i===95))
        add(at,.23,t=>.41*(noise()+.74*sin(tau*182*t)*exp(-17*t))*exp(-13*t));
    if(beat%2===0 || beat===3){
        const len=i===124?1.32:beat===2?.2:.31;
        add(at,len,t=>.38*tanh(1.6*sin(PI*root*t))*exp(-3*t));
        guitar(at,root,len,.125);
        guitar(at+.005,root*1.5,len,.096);
    }
    const keys=steps[i];
    if(!/^\d+$/.test(keys))continue;
    let end=i;
    while(steps[end+1]==='-')end++;
    const len=.21+(end-i)*.25;
    for(const k of keys){
        const hz=[164.81,196,220,246.94,293.66][k-1];
        guitar(at,hz,len,.33/keys.length);
        guitar(at+.004,hz*2.005,len,.12/keys.length);
        guitar(at+.375,hz,len,.047/keys.length);
    }
}
const wav=Buffer.alloc(44+mix.length*2);
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(1,22);
wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*2,28);wav.writeUInt16LE(2,32);
wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(mix.length*2,40);
for(let i=0;i<mix.length;i++)wav.writeInt16LE(Math.round(30800*tanh(mix[i]*1.35)),44+2*i);
fs.writeFileSync('Assets/sounds/music/riff_tide.wav',wav);
