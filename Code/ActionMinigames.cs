using System;

public abstract class ActionMinigame : MinigameBase
{
    protected ActionMinigame(BoardGameManager match) : base(match) {}
    public override int Score(int prompt,int input) => 0;
    public abstract void Prepare();
    public abstract bool Step(float dt);
    protected static void Move(PartyPlayerState p, float speed,float dt)
    {
        if(Time.Now>p.InputUntil) { p.Steering=Vector3.Zero; p.TurnInput=0; }
        if(p.TurnInput!=0 && p.Steering.Length<.01f)
            p.Facing=Rotation.FromYaw(p.TurnInput*dt*240)*p.Facing;
        p.Running=p.Steering.Length>.1f || p.Impulse.Length>50;
        p.ArenaPosition+=(p.Steering*speed+p.Impulse)*dt;
        if(p.VerticalSpeed!=0 || p.JumpHeight>0)
        {
            p.JumpHeight=Math.Max(0,p.JumpHeight+(p.VerticalSpeed-800*dt)*dt);
            p.VerticalSpeed=p.JumpHeight==0 ? 0 : p.VerticalSpeed-1600*dt;
        }
        p.Impulse*=MathF.Exp(-5.1f*dt);
    }
    protected void Spawn(float radius)
    {
        var pawns=match.Combatants.ToArray();
        for(int i=0;i<pawns.Length;i++)
        {
            var dir=Rotation.FromYaw(90+360f*i/pawns.Length)*Vector3.Forward;
            pawns[i].ArenaPosition=pawns.Length==1 ? Vector3.Zero : radius*dir;
            pawns[i].Facing=-dir;
        }
    }
}

public abstract class SurvivalGame : ActionMinigame
{
    protected SurvivalGame(BoardGameManager match) : base(match) {}
    protected bool Complete()
    {
        var pawns=match.Combatants.ToArray();
        int remaining=pawns.Count(p=>!p.Eliminated);
        foreach(var p in pawns.Where(x=>!x.Eliminated))
            p.Points=1+(int)(match.Elapsed*1000);
        return remaining==0 || (remaining==1 && match.MultipleFighters);
    }

    protected void Eliminate(PartyPlayerState p)
    {
        p.Eliminated=true;
        p.Running=false;
        p.Points=Math.Max(1,(int)(match.Elapsed*1000));
        match.PlayCue(this is LavaFloor ? "sizzle" : "trap");
    }

    public override List<PlayerScore> GetPlacements()
    {
        var fighters=match.Combatants.ToArray();
        return match.Players.OrderByDescending(p=>p.Points).Select(p=>{
            int place=1+fighters.Count(q=>q.Points>p.Points);
            int coins=place switch {1=>20,2=>12,3=>6,_=>3};
            if(!match.MultipleFighters && p.Eliminated) coins=0;
            return new PlayerScore(p.Seat,p.Points,place,coins);
        }).ToList();
    }
}

public sealed class LavaFloor : SurvivalGame
{
    public LavaFloor(BoardGameManager match) : base(match) {}
    public override string Name => "Lava Floor";
    public override string Goal => "Outrun falling tiles";
    public override string Controls => "WASD to move  ·  Space to jump  ·  Tiles fall in 0.8s";
    public const int Rows=9, Columns=13;
    public const float Width=90, Delay=.8f, LavaHeight=-158f;
    public static Vector3 Center(int index) => new((index/Columns-Rows/2)*Width,(index%Columns-Columns/2)*Width,0);
    public static int Cell(Vector3 pos)
    {
        int row=(int)MathF.Floor(pos.x/Width+Rows*.5f);
        int column=(int)MathF.Floor(pos.y/Width+Columns*.5f);
        return row<0 || row>=Rows || column<0 || column>=Columns ? -1 : row*Columns+column;
    }
    public override void Prepare()
    {
        Spawn(192);
        for(int i=0;i<Rows*Columns;i++) match.CollapseAt.Add(0);
    }
    public override bool Step(float dt)
    {
        foreach(var p in match.Players.Where(x=>!x.Eliminated))
        {
            if(p.Falling)
            {
                p.VerticalSpeed-=950*dt;
                p.ArenaPosition+=Vector3.Up*p.VerticalSpeed*dt;
                if(p.ArenaPosition.z<=LavaHeight-25)
                {
                    match.LavaSplash(p.ArenaPosition.WithZ(LavaHeight));
                    Eliminate(p);
                }
                continue;
            }
            if(match.Elapsed>=Duration) continue;
            Move(p,220,dt);
            if(p.JumpHeight>0) continue;
            int i=Cell(p.ArenaPosition);
            if(i<0 || (match.CollapseAt[i]>0 && Time.Now>=match.CollapseAt[i]))
            {
                p.Running=false;
                p.VerticalSpeed=-35;
                p.ArenaPosition=p.ArenaPosition.WithZ(-.1f);
            }
            else if(match.CollapseAt[i]==0) match.CollapseAt[i]=Time.Now+Delay;
        }
        bool finished=Complete();
        return (finished || match.Elapsed>=Duration) && !match.Players.Any(p=>p.Falling);
    }
}

public record struct RainDrop(int Id, Vector3 Position, int Value, float Lands);

public sealed class CoinRain : ActionMinigame
{
    public CoinRain(BoardGameManager match) : base(match) {}
    public override string Name => "Coin Rain";
    public override string Goal => "Collect the most";
    public override string Controls => "WASD  ·  Space to jump  ·  Bronze 1 / Silver 3 / Gold 5";
    public override int Duration => 35;
    public const float Fall=1.35f, BlastRadius=128;
    int serial;
    float next, nextBomb;
    static Vector3 Inside(Vector3 pos) => new(Math.Clamp(pos.x,-215,215),Math.Clamp(pos.y,-591,591),0);
    public override void Prepare()
    {
        next=0;
        serial=0;
        nextBomb=1;
        Spawn(163);
    }
    public static float Height(RainDrop d)
    {
        float t=Math.Clamp(1-(d.Lands-Time.Now)/Fall,0,1);
        return 16+238*(1-t*t);
    }

    void Drop(Vector3 pos,int value,float delay) => match.Drops.Add(new(++serial,Inside(pos),value,Time.Now+delay));
    public override bool Step(float dt)
    {
        var players=match.Players.ToArray();
        foreach(var p in players)
        {
            Move(p,330,dt);
            p.ArenaPosition=Inside(p.ArenaPosition);
        }
        if(match.Elapsed>=next && match.Elapsed<Duration-Fall)
        {
            next=match.Elapsed+.31f;
            int roll=Game.Random.Int(1,10);
            Drop(new Vector3(Game.Random.Int(-210,210),Game.Random.Int(-560,560),0),roll<=5 ? 1 : roll<=8 ? 3 : 5,Fall);
        }
        if(players.Length>0 && match.Elapsed>=nextBomb && match.Elapsed<Duration-Fall)
        {
            float pressure=Math.Clamp(match.Elapsed/(Duration-Fall),0,1);
            nextBomb=match.Elapsed+1.25f-.86f*pressure;
            int first=Game.Random.Int(0,players.Length-1);
            int count=pressure>.83f ? 3 : pressure>.48f ? 2 : 1;
            for(int j=0;j<count;j++)
            {
                var target=players[(first+j)%players.Length];
                var pos=j<players.Length ? target.ArenaPosition :
                    new Vector3(Game.Random.Int(-210,210),Game.Random.Int(-560,560),0);
                Drop(pos,0,Fall);
            }
            match.PlayCue("arm");
        }
        bool blasted=false;
        for(int i=match.Drops.Count-1;i>=0;i--)
        {
            var d=match.Drops[i];
            if(d.Value==0 && Time.Now<d.Lands) continue;
            if(d.Value==0)
            {
                if(!blasted) match.PlayCue("mine");
                blasted=true;
                foreach(var p in players)
                {
                    var offset=(p.ArenaPosition-d.Position).WithZ(0);
                    if(offset.Length>BlastRadius) continue;
                    p.Impulse=(offset.Length<1 ? p.Facing : offset.Normal)*1350;
                    int lost=Math.Min(4,p.Points);
                    p.Points-=lost;
                    for(int j=0;j<lost;j++) Drop(p.ArenaPosition+Rotation.FromYaw(j*90)*Vector3.Forward*104,1,.48f);
                }
            }
            else
            {
                float height=Height(d);
                var closest=players.Where(p=>p.JumpHeight<=height+12 && height<=p.JumpHeight+66)
                    .OrderBy(p=>(p.ArenaPosition-d.Position).LengthSquared).FirstOrDefault();
                if(closest!=null && (closest.ArenaPosition-d.Position).Length<=53)
                {
                    closest.Points+=d.Value;
                    match.PlayCue("coin");
                }
                else if(Time.Now<d.Lands+4) continue;
            }
            match.Drops.RemoveAt(i);
        }
        return false;
    }
}
