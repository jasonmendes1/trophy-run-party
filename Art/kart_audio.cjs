// Original mono kart cues, 44.1 kHz PCM. Run with node Art/kart_audio.cjs.
const fs=require('node:fs'),rate=44100,tau=2*Math.PI
let seed=9326
function noise(){seed=seed*16807%2147483647;return seed/1073741824-1}
function write(name,seconds,volume,loop,synth){
  const n=Math.round(seconds*rate),samples=new Float32Array(n)
  let peak=.0001
  for(let i=0;i<n;i++){
    let t=i/rate,v=synth(t,t/seconds)
    if(!loop)v*=Math.min(1,t*260,(seconds-t)*48)
    samples[i]=v;peak=Math.max(peak,Math.abs(v))
  }
  const b=Buffer.alloc(44+2*n+(loop?36:0))
  b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8)
  b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22)
  b.writeUInt32LE(rate,24);b.writeUInt32LE(2*rate,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34)
  b.write('data',36);b.writeUInt32LE(n*2,40)
  for(let i=0;i<n;i++) b.writeInt16LE(Math.round(samples[i]*volume*32766/peak),44+2*i)
  if(loop){
    let p=44+2*n
    b.write('cue ',p);b.writeUInt32LE(28,p+4);b.writeUInt32LE(1,p+8);b.writeUInt32LE(1,p+12);b.write('data',p+20)
  }
  fs.writeFileSync('Assets/sounds/cove/kart_'+name+'.wav',b)
}
const {sin,cos,exp,tanh}=Math
let low=0,air=0
function wind(){const n=noise();low+=.057*(n-low);air+=.47*(n-air);return air-low}
write('motor',2,.42,true,(t,u)=>{
  const phase=tau*48*t+.16*sin(tau*4*t)+.06*sin(tau*7.5*t)
  const ignition=(1+.2*sin(phase/2))*(.5+.5*cos(phase))**5
  const exhaust=sin(phase)+.58*sin(2*phase-.5)+.46*sin(3*phase)+.17*sin(5*phase)+.08*sin(9*phase)
  return tanh(.86*exhaust+ignition*(.74+.45*wind())+.075*wind())-.14
})
write('tyres',1,.29,true,(t,u)=>.53*wind()+.2*sin(taut(710,t)+3*sin(taut(8,t)))+.13*sin(taut(934,t)+6*sin(taut(7,t))))
function taut(f,t){return tau*f*t}
write('boost',.84,.49,false,(t,u)=>(1-u)**1.5*(wind()+.44*sin(tau*t*(83+215*t))+.17*sin(tau*t*(292+415*t))))
write('rocket',.68,.46,false,(t,u)=>(1-u)**2*(wind()+.66*sin(tau*t*(830-545*t))))
write('oil',.39,.45,false,(t,u)=>(1-u)*(.26*wind()+sin(tau*t*(279-338*t)+sin(taut(16,t))*4)))
write('hit',.59,.48,false,(t,u)=>exp(-u*5)*(1.3*wind()+sin(tau*t*(142-104*t))+.32*sin(taut(492,t))))
write('tick',.082,.27,false,(t,u)=>(1-u)**4*(sin(taut(935,t))+.3*sin(taut(1770,t))+.38*wind()))
function chime(name,notes,step){
  write(name,notes.length*step+.32,.37,false,t=>notes.reduce((sum,f,i)=>{
    const a=t-i*step
    return a<0?sum:sum+Math.min(1,a*170)*exp(-a*9)*(sin(taut(f,a))+.27*sin(taut(2*f,a)))
  },0))
}
chime('box',[466,622,932],.042)
chime('ready',[784,988,1175,1568],.065)
chime('shield',[330,494,659,988,1318],.055)
chime('lap',[523,659,784,1047,784,1047],.093)
// Launch lights, gear engagement and rushing air for the chase view.
write('lights',.24,.38,false,(t,u)=>exp(-u*3)*(sin(taut(440,t))+.38*sin(taut(880,t))+.12*wind()))
chime('launch',[880,1108.73,1318.51,1760],.044)
write('shift',.155,.37,false,(t,u)=>exp(-u*6)*(wind()+sin(tau*t*(176-410*t)))+.35*exp(-Math.abs(t-.052)*100)*wind())
write('air',2,.29,true,(t,u)=>Math.min(1,t*48,(2-t)*48)*wind()*(.83+.09*sin(taut(4,t))+.08*sin(taut(6.5,t))))
