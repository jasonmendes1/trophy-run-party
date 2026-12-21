const fs = require('node:fs'), path = require('node:path')
const rate=44100, dir='Assets/sounds/cove/', clips=new Map()
const input=process.argv[2]
const data=new Float64Array(3*rate)
const frames=s=>Math.round(s*rate)

function layer(id,start,duration,speed,volume,at=0,attack=.002,release=.06){
    const raw=fs.readFileSync(path.join(input,id+'.raw'))
    const samples=new Float32Array(raw.buffer,raw.byteOffset,raw.length/4)
    const n=frames(duration), temp=new Float64Array(n)
    let peak=0
    for(let i=0;i<n;i++){
        const pos=frames(start)+i*speed, j=Math.floor(pos)
        if(j+1>=samples.length) break
        const env=Math.min(1,i/(attack*rate),(n-1-i)/(release*rate))
        temp[i]=(samples[j]+(samples[j+1]-samples[j])*(pos-j))*env
        peak=Math.max(peak,Math.abs(temp[i]))
    }
    if(!peak) throw Error('Empty cut '+id)
    for(let i=0;i<n;i++) data[frames(at)+i]+=volume*temp[i]/peak
}
function wav(file,samples,loop=false){
    const b=Buffer.alloc(44+2*samples.length+(loop?36:0))
    b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8)
    b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22)
    b.writeUInt32LE(rate,24);b.writeUInt32LE(rate*2,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34)
    b.write('data',36);b.writeUInt32LE(2*samples.length,40)
    samples.forEach((v,i)=>b.writeInt16LE(Math.round(v*32767),44+2*i))
    if(loop){
        const p=44+2*samples.length
        b.write('cue ',p); b.writeUInt32LE(28,p+4); b.writeUInt32LE(1,p+8)
        b.writeUInt32LE(1,p+12); b.write('data',p+20)
    }
    fs.writeFileSync(file,b)
}
function save(name,level,loop=false){
    let peak=0,n=data.length
    while(!data[n-1] && n>1)n--
    const out=data.slice(0,n)
    for(let i=0;i<n;i++){
        out[i]=Math.tanh(out[i]*1.55)
        peak=Math.max(peak,Math.abs(out[i]))
    }
    for(let i=0;i<n;i++)out[i]*=level/peak
    clips.set(name,out)
    wav(dir+name+'.wav',out,loop)
    data.fill(0)
}

module.exports={layer,save,wav,clips,frames,rate,data}
