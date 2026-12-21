using System;
using static System.MathF;

public sealed partial class RivalGame
{
    public const float Finish=9600,Spacing=720,Lap=19200;
    public const int KartLaps=3;
    public const float KartFinish=Lap*KartLaps;
    public const int Obstacles=13;
    public static float Gate(int row)=>Sin(row*1.72f)*218;
    public static float FlightHeight(int row)=>260+Sin(row*1.3f)*142;
    public static float Bar(int row,float seconds)=>Sin(row*2+seconds*1.8f)*158;
    public static bool Fork(float x)=>x is >1680 and <3270 or >5930 and <7630;
    public static bool Gap(float x)=>x is >3940 and <4060 or >8320 and <8440;
    public static Vector3 Road(RivalMode mode,float x,float y)
    {
        if(mode==RivalMode.Barrage)return KartCircuit.Map.Position(x,y);
        if(mode==RivalMode.Gates) return new Vector3(x,y+325*Sin(x*.0014f),0);
        float path=380*Sin(x*.0016f)+120*Sin(x*.0027f);
        float lift=Fork(x)?Min(1,Min(Abs(x-(x<4000?1680:5930)),Abs(x-(x<4000?3270:7630)))/330):0;
        return new Vector3(x,y+path,175+132*Sin(x*.0021f)+96*lift*(y>0?1:0));
    }
    public static Vector3 Tangent(RivalMode mode,float x)=>(Road(mode,x+2,0)-Road(mode,x-2,0)).WithZ(0).Normal;
    public static Vector3 World(RivalMode mode,Vector3 position)=>Road(mode,position.x,position.y)+Vector3.Up*position.z;
    public const float RollSeconds=1.2f;
    public static float Reel(float deadline)
    {
        float remaining=Math.Clamp((deadline-Time.Now)/RollSeconds,0f,1f);
        return 12*(1-remaining*remaining);
    }
    public static string PowerIcon(int item)=>item switch{1=>"turbo",2=>"shield",3=>"rocket",4=>"oil",_=>"chest"};
    public static string PowerName(int item)=>item switch{1=>"Turbo",2=>"Shield",3=>"Rocket",4=>"Oil slick",_=>"Empty"};
    public static Vector3 Box(int i)=>new Vector3(KartCircuit.Map.Boxes[i/4]*KartCircuit.Step,(i%4-1.5f)*135,0);
    static float Ahead(float x,float target)
    {
        float distance=(target-x)%Lap;
        return distance<0?distance+Lap:distance;
    }
    void UsePower(PartyPlayerState p)
    {
        if(p.Gear<=0 || (p.Gear==4 && KartCircuit.Map.Air(p.ArenaPosition.x))){p.DashReady=0;return;}
        switch(p.Gear)
        {
            case 1:p.BoostUntil=Time.Now+2;break;
            case 2:p.ShieldUntil=Time.Now+4;break;
            case 3:match.Shots.Add(new(p.Seat,p.ArenaPosition,Vector3.Forward*(KartMotion.Turbo*1.3f),Time.Now));break;
            case 4:match.Shots.Add(new(p.Seat,p.ArenaPosition-Vector3.Forward*81,Vector3.Zero,Time.Now));break;
        }
        match.PlayCue(p.Gear==1?"kart_boost":"kart_"+PowerIcon(p.Gear));
        p.Gear=0;
    }
    void Hazards()
    {
        for(int i=match.Shots.Count-1;i>=0;i--)
        {
            var shot=match.Shots[i];
            bool oil=shot.Velocity.Length<1;
            var pos=shot.At(Time.Now);
            bool remove=Time.Now-shot.Born>(oil?9:3.2f);
            foreach(var p in fighters)
            {
                if(p.Seat==shot.Owner || (oil && KartCircuit.Map.Air(p.ArenaPosition.x)) || Abs(p.ArenaPosition.y-pos.y)>60 || Abs(Ahead(pos.x,p.ArenaPosition.x+Lap/2)-Lap/2)>73) continue;
                if(p.ShieldUntil<=Time.Now)
                {
                    p.Speed*=.23f;
                    p.Kart.Hit();
                    p.SpinUntil=Time.Now+.72f;
                    p.BoostUntil=0;
                    match.PlayCue("kart_hit");
                }
                else { p.ShieldUntil=0; match.PlayCue("kart_shield"); }
                remove=true;
                break;
            }
            if(remove) match.Shots.RemoveAt(i);
        }
    }

    void Drive(PartyPlayerState p,float dt)
    {
        var input=p.InputUntil>=Time.Now && p.SpinUntil<Time.Now?p.Steering:Vector3.Zero;
        if(p.Gear<0 && Time.Now>=p.ItemReadyAt) p.Gear=-p.Gear;
        float x=p.ArenaPosition.x, next=x, y=p.ArenaPosition.y;
        ref var kart=ref p.Kart;
        kart.Speed=p.Speed;
        float reward=kart.Step(ref next,ref y,input.x,input.y,p.Braking && p.InputUntil>=Time.Now,
            p.BoostUntil>Time.Now,p.SpinUntil>Time.Now,dt);
        p.Speed=kart.Speed;
        p.Lean=kart.Wheel;
        p.KartAngle=kart.Heading*180/PI;
        p.Drifting=kart.Sliding;
        p.DriftReady=kart.Charged;
        p.Drafting=kart.Drafting && p.BoostUntil<=Time.Now;
        if(reward>0 && p.InputUntil>=Time.Now && Time.Now+reward>p.BoostUntil)
        {
            p.BoostUntil=Time.Now+reward;
            match.PlayCue("kart_boost");
        }
        for(int i=0;i<match.Pickups.Count;i++)
        {
            var box=Box(i);
            if(p.Gear!=0 || match.Pickups[i]>Time.Now || Ahead(x,box.x)>next-x || Abs(y-box.y)>61) continue;
            match.Pickups[i]=Time.Now+3;
            // Reserve the result so the reel lands on it. Negative items cannot be used.
            p.Gear=-Game.Random.Int(1,4);
            p.ItemReadyAt=Time.Now+RollSeconds;
        }
        if(!KartCircuit.Map.Air(x) && KartCircuit.Map.Air(next))match.PlayCue("kart_launch");
        if(KartCircuit.Map.Air(x) && !KartCircuit.Map.Air(next))match.PlayCue("land");
        if(KartCircuit.Map.Boost(x,next,y))
        {
            p.BoostUntil=Max(p.BoostUntil,Time.Now+1.18f);
            match.PlayCue("kart_boost");
        }
        p.ArenaPosition=new Vector3(next,y,0);
        p.Facing=Rotation.FromYaw(p.KartAngle)*KartCircuit.Map.Forward(next,y);
    }

    bool RaceStep(float dt)
    {
        const float runSpeed=380;
        var grabber=Mode==RivalMode.Hurdles ? match.Grabber : null;
        grabber?.Step(fighters,dt,runSpeed);
        bool kart=Mode==RivalMode.Barrage;
        if(kart)
        {
            Hazards();
            foreach(var driver in fighters) driver.Kart.InWake=false;
            // Draft behind a kart on the same road.
            foreach(var p in fighters)
            foreach(var q in fighters)
            {
                if(q.Seat<=p.Seat) continue;
                float dy=p.ArenaPosition.y-q.ArenaPosition.y;
                if(Abs(dy)>=92) continue;
                float dx=Ahead(q.ArenaPosition.x,p.ArenaPosition.x+Lap/2)-Lap/2;
                float scale=KartMotion.RoadScale(p.ArenaPosition.x,(p.ArenaPosition.y+q.ArenaPosition.y)*.5f,out _,out _);
                float gap=Abs(dx)*scale;
                if(gap is >115 and <570 && Abs(dy)<72 && Min(p.Speed,q.Speed)>KartMotion.Cruise*.6f)
                {
                    var follower=dx>0?q:p;
                    follower.Kart.InWake=true;
                }
            }
        }
        bool finished=false;
        foreach(var p in fighters)
        {
            if(kart) Drive(p,dt);
            else
            {
                var old=p.ArenaPosition;
                bool flight=Mode==RivalMode.Gates;
                if(flight)
                {
                    var stick=p.InputUntil>=Time.Now?p.Steering:Vector3.Zero;
                    p.Lean+=(stick.y-p.Lean)*dt*6;
                    p.Speed+=(stick.x*265-p.Speed)*dt*6;
                    float speed=p.BoostUntil>Time.Now?515:p.SpinUntil>Time.Now?245:351;
                    p.ArenaPosition=old+new Vector3(speed,p.Lean*374,p.Speed)*dt;
                }
                else Move(p,grabber?.Speed(p,runSpeed) ?? runSpeed,dt);
                float x=Math.Clamp(p.ArenaPosition.x,0,Finish);
                float y=Math.Clamp(p.ArenaPosition.y,-310,310);
                if(!flight)
                {
                    // Player input is in world space. Subtract the bend from the lane
                    // offset to keep forward aligned with the view at any point.
                    y=Math.Clamp(p.ArenaPosition.y+Road(Mode,old.x,0).y-Road(Mode,x,0).y,-310,310);
                    if(Fork(x) && Abs(y)<73) y=(old.y<0?-1:1)*73;
                    if(Gap(x) && p.JumpHeight<6)
                    {
                        x=(x<5000?3940:8320)-157;
                        p.Impulse=Vector3.Zero;
                        match.PlayCue("trap");
                    }
                }
                p.ArenaPosition=new Vector3(x,y,flight?Math.Clamp(p.ArenaPosition.z,72,473):0);
                int row=p.DashHits+1;
                if(row<=Obstacles && x>=row*Spacing)
                {
                    p.DashHits=row;
                    if(flight)
                    {
                        bool hit=Square(y-Gate(row))+Square(p.ArenaPosition.z-FlightHeight(row))<118*118;
                        if(hit)p.BoostUntil=Time.Now+1.15f;else p.SpinUntil=Time.Now+.8f;
                        match.PlayCue(hit?"coin":"trap");
                    }
                    else if(p.JumpHeight<46 && (row%3!=0 || Abs(y-Bar(row,match.Elapsed))<190))
                    {
                        p.Impulse=-Vector3.Forward*960;
                        match.PlayCue("trap");
                    }
                }
            }
        }
        if(kart) ResolveKarts();
        foreach(var p in fighters)
        {
            p.Points=(int)Math.Clamp(p.ArenaPosition.x,0,kart?KartFinish:Finish);
            if(p.Points>=(kart?KartFinish:Finish)) finished=true;
        }
        return finished;
    }
    static float Square(float x)=>x*x;

    void Pilot(PartyPlayerState bot)
    {
        var opponent=fighters.FirstOrDefault(x=>x!=bot && !x.Eliminated);
        if(opponent==null || bot.Eliminated || bot.Hull==0 || bot.StunnedUntil>Time.Now)return;
        var pos=bot.ArenaPosition;
        var aim=opponent.ArenaPosition-pos;
        float range=aim.Length;
        bool act=false,jump=false;
        int row=bot.DashHits+1;
        switch(Mode)
        {
            case RivalMode.Barrage:
                float lane=KartCircuit.Map.Target(pos.x,pos.y,bot.Seat);
                aim=new Vector3(1,bot.Kart.PilotSteer(pos.x,pos.y,lane),0);
                act=bot.Gear>0;
                break;
            case RivalMode.Gates:
                aim=new Vector3(Math.Clamp((FlightHeight(row)-pos.z)/66,-1,1),Math.Clamp((Gate(row)-pos.y)/81,-1,1),0);
                break;
            case RivalMode.Hurdles:

                float d=row*Spacing-pos.x;
                var waypoint=Road(Mode,pos.x+125,-143);
                aim=(waypoint-World(Mode,pos)).WithZ(0);
                jump=(d>66 && d<156 && row%5!=0) || 3940-pos.x is >25 and <87 || 8320-pos.x is >25 and <87;
                bool grab=bot.HoldingSeat>=0 ? Time.Now-bot.GrabStarted<.85f :
                    !jump && match.Elapsed>1.5f && opponent.ArenaPosition.x>pos.x && range<125;
                if(match.Grabber?.InputHeld(bot,grab,bot.GrabberSeat>=0 && Time.Now>=bot.NextStruggle+.18f)==true)
                    jump=false;
                break;
            case RivalMode.Broadside:
                aim=new Vector3(range>362?.8f:0,Vector3.Dot(bot.Facing,aim.Normal),0);
                act=Abs(aim.y)<.22f;
                break;
            case RivalMode.Pearl:
                aim=new Vector3(0,Sin(match.Elapsed*2),0);
                act=bot.Hook==0;
                break;
            case RivalMode.Hill:
                aim=range<76?opponent.ArenaPosition-pos:match.Objective-pos;
                act=range<55 && Vector3.Dot(bot.Facing,aim.Normal)>.3f;
                break;
            case RivalMode.Crown:
                if(range<86 && Time.Now>=bot.PunchReady) Punch(bot);
                if(Holder==opponent && range<131 && Time.Now>unlock) act=true;
                if(Holder==bot)
                    aim=Spoke((int)(match.Elapsed*.65f)%4,480)-pos;
                else if(Holder==null || opponent.ArenaPosition.z==Summit)
                {
                    if(pos.z==Summit || bot.LaunchLevel>=2*StepUp) aim=-pos;
                    else
                    {
                        float next=Max(pos.z,bot.LaunchLevel)+StepUp;
                        var roof=ledges.Where(l=>l.Height==next)
                            .OrderBy(l=>Square(l.X-pos.x)+Square(l.Y-pos.y)).First();
                        aim=new Vector3(roof.X,roof.Y,0)-pos;
                    }
                }
                aim=aim.WithZ(0);
                if(aim.Length<32 && Holder==null && pos.z==Summit) aim=Vector3.Zero;
                else bot.LeapUntil=Time.Now+.16f;
                break;
            case RivalMode.Fuse:
                var threat=Holder?.ArenaPosition??match.Objective;
                var escape=pos-threat;
                if(Abs(pos.x)>345 && Sign(pos.x)==Sign(escape.x))escape.x=-pos.x;
                if(Abs(pos.y)>671 && Sign(pos.y)==Sign(escape.y))escape.y=-pos.y;
                aim=escape.WithZ(0);
                act=Holder==bot && Time.Now>unlock+.32f;
                break;
            case RivalMode.Ink:aim=new Vector3(Sin(match.Elapsed*1.1f),Cos(match.Elapsed*.9f),0)*InkCorner-pos;act=true;break;
            case RivalMode.Mines:
                aim=match.Objective-pos;
                if(range<295 && bot.DashReady<=Time.Now)
                {
                    if(range>1) bot.Facing=(opponent.ArenaPosition-pos).Normal;
                    Act(bot);
                }
                var danger=match.Shots.FirstOrDefault(s=>s.Owner!=bot.Seat && Distance(bot,s.Start)<MineRadius+22);
                if(danger.Born>0) aim=(pos-danger.Start).Length>1 ? pos-danger.Start : Vector3.Forward;
                else if(aim.Length<50) aim=Vector3.Zero;
                break;
        }
        bot.Steering=Mode!=RivalMode.Barrage && aim.Length>1?aim.Normal:aim;
        if(!Vehicle && bot.HoldingSeat<0 && aim.Length>.1f && (Mode!=RivalMode.Hill || Time.Now-bot.ActedAt>.33f))bot.Facing=aim.Normal;
        bot.InputUntil=Time.Now+.35f;
        if(jump && bot.JumpHeight==0 && Time.Now>bot.JumpReady && !bot.Linked)
        {
            bot.VerticalSpeed=560;
            bot.JumpReady=Time.Now+.82f;
        }
        if(act)Act(bot);
    }
}
