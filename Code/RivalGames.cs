using System;

public enum RivalMode { Broadside, Crown, Fuse, Ink, Hill, Pearl, Mines, Hurdles, Gates, Barrage }
public record struct ArenaShot(int Owner,Vector3 Start,Vector3 Velocity,float Born)
{
    public Vector3 At(float time) => Start+Velocity*Math.Max(0,time-Born);
}

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public NetList<ArenaShot> Shots {get;}=new();
    [Sync(SyncFlags.FromHost)] public NetList<int> Ink {get;}=new();
    [Sync(SyncFlags.FromHost)] public int Carrier {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public Vector3 Objective {get;set;}
    [Sync(SyncFlags.FromHost)] public float Detonate {get;set;}
}

public sealed partial class RivalGame : ActionMinigame
{
    public readonly RivalMode Mode;
    public RivalGame(BoardGameManager m,RivalMode mode):base(m) => Mode=mode;
    public bool Race => (int)Mode>=(int)RivalMode.Hurdles;
    public override int Duration => Race ? 45 : Mode==RivalMode.Fuse ? 32 : 35;
    static readonly (string Name,string Icon,string Goal,string Verb)[] Cards={
        ("Broadside Bay","items/cannonball","Hit rivals with cannonballs","Fire"),
        ("Crown Corsairs","items/trophy","Steal the crown and hold it","Snatch"),
        ("Fuse Relay","items/powderkeg","Pass the bomb before it bursts","Pass"),
        ("Ink Raiders","crew/inky","Own the most tiles at the buzzer","Splash"),
        ("Tide King","spaces/star","Control the moving gold circle","Shove"),
        ("Pearl Heist","items/hook","Bank the pearl at the gold vault","Steal"),
        ("Mine Dancers","items/landmine","Trap rivals in timed blasts","Plant"),
        ("Jetty Jump","crew/skipper","Jump the striped hurdles to win","Boost"),
        ("Reef Rally","items/warpportal","Thread the gates for a speed boost","Sideswipe"),
        ("Cannon Run","spaces/battle","Dodge mines and shoot racers ahead","Fire")
    };
    public override string Name=>Cards[(int)Mode].Name;
    public string Icon=>Cards[(int)Mode].Icon;
    public override string Goal=>Cards[(int)Mode].Goal;
    public string Verb=>Cards[(int)Mode].Verb;
    public override string Controls=>(Race?"W forward · A/D steer":"WASD move")+"  ·  Space jump  ·  E / Click "+Verb;
    public string Progress(PartyPlayerState p) => Race ? $"{(int)(p.Points*100/Finish)}%" : $"{p.Points} pts";
    public string Hint(PartyPlayerState p)
    {
        string action=p.DashReady>Time.Now ? $"{Verb} {p.DashReady-Time.Now:0.0}s" : $"E / Click {Verb}";
        string status=Mode switch {
            RivalMode.Fuse=>$"{(match.Carrier==p.Seat?"PASS IT!":"Avoid the bomb")} {Math.Max(0,match.Detonate-Time.Now):0.0}s",
            RivalMode.Crown=>match.Carrier==p.Seat?"Run!":"Take the crown",
            RivalMode.Pearl=>match.Carrier==p.Seat?"Reach the gold circle":"Steal the pearl",
            RivalMode.Hill=>"Hold gold alone",
            RivalMode.Ink=>"Paint by running",
            RivalMode.Mines=>"Jump over blasts",
            RivalMode.Broadside=>"Aim with WASD",
            _=>$"{(int)(100*p.ArenaPosition.x/Finish)}%  ·  Hold W"
        };
        var cpu=match.DummySeat>=0 ? $"   ·   CPU {Progress(match.Seats[match.DummySeat])}" : "";
        return $"{status}   ·   Space jump   ·   {action}{cpu}";
    }
    const float LimitX=216,LimitY=602;
    public static readonly Vector3 Vault=new(0,520,0);
    public static Vector3 Cell(int i)=>new((i/13-2)*96,(i%13-6)*96,0);
    float unlock,nextTick,think;
    int explosions;
    PartyPlayerState[] fighters;
    PartyPlayerState Holder=>fighters.FirstOrDefault(x=>x.Seat==match.Carrier);
    static float Distance(PartyPlayerState p,Vector3 point)=>(point-p.ArenaPosition).Length;

    public override void Prepare()
    {
        fighters=match.Combatants.ToArray();
        match.Carrier=-1;
        match.Objective=Mode==RivalMode.Pearl ? -Vault : Vector3.Zero;
        match.Detonate=0;
        unlock=nextTick=think=0;
        explosions=0;
        Spawn(180);
        for(int i=0;i<fighters.Length;i++)
        {
            var p=fighters[i];
            p.DashReady=0;
            if(Race)
            {
                p.ArenaPosition=new Vector3(0,(i-(fighters.Length-1)*.5f)*78,0);
                p.Facing=Vector3.Forward;
            }
        }
        if(Mode==RivalMode.Pearl)
        {
            for(int i=0;i<fighters.Length;i++)
                fighters[i].ArenaPosition=new Vector3((i-(fighters.Length-1)*.5f)*53,0,0);
        }
        if(Mode==RivalMode.Ink) for(int i=0;i<65;i++) match.Ink.Add(-1);
        if(Mode==RivalMode.Fuse) match.Carrier=fighters[Game.Random.Int(0,fighters.Length-1)].Seat;
    }

    void Give(PartyPlayerState p)
    {
        match.Carrier=p.Seat;
        unlock=Time.Now+.72f;
        match.PlayCue("item");
    }

    void Paint(PartyPlayerState p,float radius)
    {
        for(int i=0;i<match.Ink.Count;i++)
        {
            if(match.Ink[i]==p.Seat || Distance(p,Cell(i))>radius) continue;
            if(match.Ink[i]>=0) match.Seats[match.Ink[i]].Points--;
            match.Ink[i]=p.Seat;
            p.Points++;
        }
    }

    public void Act(PartyPlayerState p)
    {
        if(p.DashReady>Time.Now) return;
        var origin=p.ArenaPosition;
        var dir=p.Facing;
        p.DashReady=Time.Now+1.15f;
        switch(Mode)
        {
            case RivalMode.Broadside:
            case RivalMode.Barrage:
                if(Race) dir=Vector3.Forward;
                p.DashReady=Time.Now+(Race?1.15f:.56f);
                match.Shots.Add(new(p.Seat,origin,dir*(Race?940:640),Time.Now));
                match.PlayCue("dash");
                return;
            case RivalMode.Mines:
                match.Shots.Add(new(p.Seat,origin,Vector3.Zero,Time.Now));
                match.PlayCue("arm");
                return;
            case RivalMode.Ink:
                Paint(p,165);
                p.DashReady=Time.Now+2.6f;
                match.PlayCue("warp");
                return;
            case RivalMode.Hurdles:
                p.Impulse=Vector3.Forward*1040;
                p.DashReady=Time.Now+3;
                break;
            case RivalMode.Gates:
            case RivalMode.Hill:
                foreach(var q in fighters)
                {
                    if(q==p || Distance(q,origin)>156 || q.JumpHeight>46) continue;
                    var away=(q.ArenaPosition-origin).Normal;
                    q.Impulse=Race ? new Vector3(-560,MathF.Sign(away.y)*780,0) : away*1320;
                }
                break;
            default:
                var other=fighters.Where(q=>q!=p && Distance(q,origin)<147 && q.JumpHeight<50 &&
                    (Mode==RivalMode.Fuse ? match.Carrier==p.Seat : q.Seat==match.Carrier))
                    .OrderBy(q=>Distance(q,origin)).FirstOrDefault();
                if(other!=null && Time.Now>=unlock)
                {
                    Give(Mode==RivalMode.Fuse?other:p);
                    other.Impulse=(other.ArenaPosition-origin).Normal*650;
                    return;
                }
                p.Impulse=dir*620;
                break;
        }
        match.PlayCue("dash");
    }

    void Projectiles()
    {
        bool mines=Mode==RivalMode.Mines;
        for(int i=match.Shots.Count-1;i>=0;i--)
        {
            var s=match.Shots[i];
            var pos=s.At(Time.Now);
            float age=Time.Now-s.Born;
            if(mines && age<1.6f) continue;
            bool hit=false;
            foreach(var q in fighters)
            {
                if(q.Seat==s.Owner || q.JumpHeight>45 || Distance(q,pos)>(mines?148:45)) continue;
                hit=true;
                if(Race) q.Impulse=new Vector3(-1130,0,0);
                else
                {
                    match.Seats[s.Owner].Points++;
                    q.Impulse=(mines?(q.ArenaPosition-pos).Normal:s.Velocity.Normal)*740;
                }
                if(!mines) break;
            }
            if(hit || mines) match.PlayCue(hit?"mine":"trap");
            if(mines || hit || age>2.1f || (!Race && (Math.Abs(pos.x)>250 || Math.Abs(pos.y)>650)))
                match.Shots.RemoveAt(i);
        }
    }

    public override bool Step(float dt)
    {
        if(fighters.Any(x=>!x.Occupied && x.Seat!=match.DummySeat)) fighters=match.Combatants.ToArray();
        if(fighters.Length==0) return true;
        if(Mode==RivalMode.Fuse && (match.Detonate==0 || Holder==null))
        {
            match.Carrier=Holder?.Seat??fighters[0].Seat;
            match.Detonate=Time.Now+6;
        }
        if(Mode==RivalMode.Hill)
            match.Objective=new Vector3(104*MathF.Sin(match.Elapsed*1.35f),445*MathF.Sin(match.Elapsed*.57f),0);
        if(match.DummySeat>=0 && Time.Now>=think)
        {
            think=Time.Now+.13f;
            Pilot(match.Seats[match.DummySeat]);
        }
        if(Race) return RaceStep(dt);
        foreach(var p in fighters)
        {
            bool carrying=p.Seat==match.Carrier && Mode!=RivalMode.Fuse;
            Move(p,carrying?222:282,dt);
            var pos=p.ArenaPosition;
            p.ArenaPosition=new Vector3(Math.Clamp(pos.x,-LimitX,LimitX),Math.Clamp(pos.y,-LimitY,LimitY),0);
            if(Mode==RivalMode.Ink && p.JumpHeight<5) Paint(p,68);
        }
        Projectiles();
        if(Mode is RivalMode.Pearl or RivalMode.Crown)
        {
            if(Holder==null && Time.Now>=unlock)
            {
                var pick=fighters.OrderBy(x=>Distance(x,match.Objective)).First();
                if(Distance(pick,match.Objective)<60) Give(pick);
            }
            if(Mode==RivalMode.Pearl && Holder is {} thief && Distance(thief,Vault)<90)
            {
                thief.Points++;
                match.Carrier=-1;
                match.Objective=new Vector3(Game.Random.Int(-155,155),-500,0);
                unlock=Time.Now+.55f;
                match.PlayCue("coin");
            }
        }
        if(Mode==RivalMode.Fuse && Time.Now>=match.Detonate)
        {
            foreach(var p in fighters) if(p!=Holder) p.Points++;
            match.PlayCue("mine");
            if(++explosions>=5) return true;
            int index=Array.IndexOf(fighters,Holder);
            match.Carrier=fighters[(index+1)%fighters.Length].Seat;
            match.Detonate=Time.Now+6;
            unlock=Time.Now+.6f;
        }
        if(Time.Now>=nextTick)
        {
            nextTick=Time.Now+.5f;
            if(Mode==RivalMode.Crown && Holder!=null) Holder.Points++;
            if(Mode==RivalMode.Hill)
            {
                var inside=fighters.Where(x=>Distance(x,match.Objective)<115 && x.JumpHeight<12).ToArray();
                if(inside.Length==1) inside[0].Points++;
            }
        }
        return false;
    }

    public override List<PlayerScore> GetPlacements()
    {
        return match.Players.Select(p=>{
            int place=1+match.Combatants.Count(q=>q.Points>p.Points);
            return new PlayerScore(p.Seat,p.Points,place,p.Points==0?0:place switch{1=>20,2=>12,3=>6,_=>3});
        }).ToList();
    }
}
