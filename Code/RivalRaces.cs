using System;

public sealed partial class RivalGame
{
    public const float Finish=9600,Spacing=720;
    public const int Obstacles=13;
    public static float Gate(int row)=>MathF.Sin(row*1.72f)*218;
    public static float Buoy(int row,int slot)=>-280+((row*197+slot*213)%560);
    public static float Bar(int row,float seconds)=>MathF.Sin(row*2+seconds*1.8f)*158;
    public bool Blocked(int row,float y,float seconds)
    {
        if(Mode==RivalMode.Hurdles) return row%3!=0 || Math.Abs(y-Bar(row,seconds))<190;
        if(Mode==RivalMode.Gates) return Math.Abs(y-Gate(row))>88;
        return Math.Abs(y-Buoy(row,0))<54 || Math.Abs(y-Buoy(row,1))<54;
    }

    bool RaceStep(float dt)
    {
        Projectiles();
        bool finished=false;
        foreach(var p in fighters)
        {
            Move(p,p.Seat==match.DummySeat?339:380,dt);
            var position=p.ArenaPosition;
            float x=Math.Clamp(position.x,0,Finish);
            float y=Math.Clamp(position.y,-310,310);
            p.ArenaPosition=new Vector3(x,y,0);
            int row=p.DashHits+1;
            if(row<=Obstacles && x>=row*Spacing)
            {
                p.DashHits=row;
                bool gate=Mode==RivalMode.Gates;
                if(Blocked(row,y,match.Elapsed))
                {
                    if(gate || p.JumpHeight<46)
                    {
                        p.Impulse=Vector3.Forward*(gate?-850:-1370);
                        match.PlayCue(gate?"trap":"mine");
                    }
                }
                else if(gate)
                {
                    p.Impulse=Vector3.Forward*1220;
                    match.PlayCue("coin");
                }
            }
            p.Points=(int)x;
            if(x>=Finish) finished=true;
        }
        return finished;
    }

    void Pilot(PartyPlayerState bot)
    {
        var opponent=fighters.FirstOrDefault(x=>x!=bot);
        if(opponent==null) return;
        var pos=bot.ArenaPosition;
        var aim=opponent.ArenaPosition-pos;
        float range=aim.Length;
        bool act=false,jump=false;
        if(Race)
        {
            int row=bot.DashHits+1;
            float ahead=row*Spacing-pos.x;
            float side=Mode==RivalMode.Gates?Gate(row):Mode==RivalMode.Barrage?opponent.ArenaPosition.y:0;
            aim=new Vector3(150,Math.Clamp(side-pos.y,-135,135),0);
            jump=row<=Obstacles && ahead>60 && ahead<166 && Mode!=RivalMode.Gates &&
                Blocked(row,pos.y,match.Elapsed) && row%5!=0;
            act=Mode==RivalMode.Hurdles ? ahead>380 && row%2==0 :
                Mode==RivalMode.Barrage ? opponent.ArenaPosition.x>pos.x : range<120;
        }
        else
        {
            var run=new Vector3(158*MathF.Sin(match.Elapsed*2),MathF.Cos(match.Elapsed*.9f)*520,0)-pos;
            switch(Mode)
            {
                case RivalMode.Hill:
                    aim=match.Objective-pos;
                    act=range<135;
                    break;
                case RivalMode.Pearl:
                case RivalMode.Crown:
                    if(Holder==null) aim=match.Objective-pos;
                    else if(Holder==bot) aim=Mode==RivalMode.Pearl?Vault-pos:run;
                    else act=range<135 && Time.Now>unlock;
                    break;
                case RivalMode.Fuse:
                    if(Holder!=bot) aim=run;
                    else act=range<130 && Time.Now>unlock;
                    break;
                case RivalMode.Ink:
                    aim=run;
                    act=true;
                    break;
                case RivalMode.Broadside:
                    act=range<810;
                    jump=((int)match.Elapsed%3!=0) && match.Shots.Any(s=>s.Owner!=bot.Seat && Distance(bot,s.At(Time.Now))<190);
                    break;
                case RivalMode.Mines:
                    act=range<205;
                    if(range<68) aim=run;
                    break;
            }
        }
        bot.Steering=aim.Length<12?Vector3.Zero:aim.Normal;
        if(bot.Steering.Length>.1f) bot.Facing=bot.Steering;
        bot.InputUntil=Time.Now+.35f;
        if(jump && bot.JumpHeight==0 && Time.Now>bot.JumpReady)
        {
            bot.VerticalSpeed=560;
            bot.JumpReady=Time.Now+.82f;
        }
        if(act) Act(bot);
    }
}
