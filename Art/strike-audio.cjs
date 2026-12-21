// Run node Art/strike-audio.cjs <directory of decoded CC0 sources> from project root.
// Decode each Freesound HQ MP3 with ffmpeg -i ID.mp3 -ac 1 -ar 44100 -f f32le ID.raw
const {layer,save,wav,clips,frames,rate,data}=require('./foley.cjs')

// Wet pops sit above a slower, rolling bed of volcanic noise.
layer(145036,.12,1.81,.75,.9,0,.075,.53)
layer(456806,1.68,1.56,1.07,.77,.03,.08,.28)
layer(456806,6.21,1.14,.68,.62,.34,.15,.25)
save('eruption',.42)
layer(683522,1.56,1.15,1.04,.79,0,.012,.7)
layer(145036,1.36,.71,1.19,.87,0,.004,.38)
save('lavahiss',.32)

// Slow powder boom, distant echo, then a short falling whistle.
layer(187767,.131,1.95,.83,.94,0,.001,.87)
layer(621003,0,1.38,.69,.83,0,.001,.55)
save('broadside',.56)
let phase=0
for(let i=0;i<frames(.61);i++){
    const t=i/frames(.61)
    phase+=2*Math.PI*(1260-810*t*t+30*Math.sin(28*t))/rate
    data[i]=Math.sin(phase)*t*Math.min(1,17*(1-t))
}
layer(389590,.02,.29,.74,.94,.32)
save('flyby',.105)
layer(536777,.026,.97,.86,.97)
layer(621003,0,.68,.9,.72)
save('timber',.43)

// Rifle crack with a long reflection and two casing bounces.
layer(182790,.417,1.18,1.08,.96,0,.0005,.48)
layer(815476,0,1.28,1.12,.42,0,.0003,.53)
save('rifle',.51)
layer(777886,0,.24,1.08,.72)
layer(777886,0,.21,1.2,.27,.15)
save('brass',.17)
layer(138478,0,.28,1.04,.9)
save('bullet',.29)

// Wider lower report, multiple pellet hits, then a distinct mechanical cycle.
layer(257963,.023,1.16,.83,1,0,.001,.6)
save('scatter',.52)
for(const [offset,speed] of [[0,.78],[.027,1.1],[.063,.91],[.092,1.22]])
    layer(138478,0,.27,speed,.77,offset)
save('pellets',.32)
layer(370344,.044,.76,1.14,.85)
save('rack',.27)
layer(389590,.015,.25,1.25,1)
save('swing',.24)
for(let i=0;i<4;i++){
    layer(369323,[.585,2.38,4.27,16.75][i],.44,[.95,.88,1.04,.91][i],1,0,.001,.18)
    layer(269023,.235,.36,[1.09,.92,.99,1.15][i],.7,.008)
    save('punch'+i,.53)
}

// Compact versions for overlapping volleys in Broadside Bay.
layer(187767,.131,.66,1.11,.8,0,.002,.37)
layer(187767,.131,.49,1.26,.55,.084,.002,.26)
save('volley',.28)
layer(536777,.044,.48,1.19,.8)
save('hull',.24)
layer(621003,0,1.47,.84,.97)
layer(536777,.027,1.04,.77,.5,.136)
save('keg',.47)

// Audition the five actions with the same timing used in BoardStrike.
const preview=new Float64Array(rate*12)
for(const [name,time] of Object.entries({eruption:0,lavahiss:1.38,broadside:2.9,flyby:3.39,timber:4,
    rifle:5.6,bullet:5.78,brass:6.18,scatter:7.5,pellets:7.68,rack:8.05,swing:9.5,punch0:9.68,swing2:10.6,punch1:10.78})){
    clips.get(name==='swing2'?'swing':name).forEach((v,i)=>preview[frames(time)+i]+=v)
}
wav('Art/StrikePreview.wav',preview)
