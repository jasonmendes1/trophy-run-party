using System;

public enum RivalMode { Broadside, Crown, Fuse, Ink, Hill, Pearl, Mines, Hurdles, Gates, Barrage, Snowball }
public record struct ArenaShot(int Owner,Vector3 Start,Vector3 Velocity,float Born)
{
    public Vector3 At(float time) => Start+Velocity*Math.Max(0,time-Born);
}

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public NetList<float> Pickups {get;}=new();
    [Sync(SyncFlags.FromHost)] public NetList<ArenaShot> Shots {get;}=new();
    [Sync(SyncFlags.FromHost)] public NetList<int> Ink {get;}=new();
    [Sync(SyncFlags.FromHost)] public int Carrier {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public Vector3 Objective {get;set;}
    [Sync(SyncFlags.FromHost)] public float RelayDeadline {get;set;}
}

public sealed partial class RivalGame : ActionMinigame
{
    public readonly RivalMode Mode;
    public RivalGame(BoardGameManager m,RivalMode mode):base(m) => Mode=mode;
    public bool Race => Mode is RivalMode.Hurdles or RivalMode.Gates or RivalMode.Barrage;
    public override int Duration => Mode==RivalMode.Crown ? 45 : Mode==RivalMode.Snowball ? 60 : Mode==RivalMode.Barrage ? 120 : Mode==RivalMode.Fuse ? 85 : Race ? 50 : 35;
    static readonly (string Name,string Icon,string Goal,string Verb)[] Cards={
        ("Broadside Bay","items/cannonball","Sink rival ships · 1 point per sinking","Volley"),
        ("Crown Corsairs","items/trophy","Steal the crown and hold it","Snatch"),
        ("Fuse Relay","items/larva","Last survivor wins each round · Most wins over 3 rounds","Throw"),
        ("Ink Raiders","crew/inky","Own the most tiles at the buzzer","Splash"),
        ("Tide King","spaces/star","Control the moving gold circle","Shove"),
        ("Pearl Heist","items/hook","Hook pearls before your rivals","Cast"),
        ("Mine Dancers","items/landmine","Hold the gold record solo • Blast rivals off","Toss"),
        ("Jetty Jump","crew/skipper","Leap hurdles and grab rivals","Grab"),
        ("Reef Rally","items/warpportal","Fly through the rings","Bank"),
        ("Corsair Karts","karts/chest","Win the three-lap grand prix","Use item"),
        ("Snowball Dodgeball","items/snowball","Each hit scores 1 point • Respawn in 3 seconds","Throw")
    };
    public override string Name=>Cards[(int)Mode].Name;
    public string Icon=>Cards[(int)Mode].Icon;
    public override string Goal=>Cards[(int)Mode].Goal;
    public string Verb=>Cards[(int)Mode].Verb;
    public bool Parkour=>Mode is RivalMode.Crown or RivalMode.Fuse;
    public bool Vehicle=>Mode is RivalMode.Broadside or RivalMode.Gates or RivalMode.Barrage;
    public override string Controls=>Mode switch {
        RivalMode.Snowball=>"WASD move · Mouse aim · Click throw · Ctrl/C crouch · Space jump",
        RivalMode.Fuse=>"WASD run · E / Click throw · Red means lethal",
        RivalMode.Crown=>"WASD move · Space jump · E steal · Click punch",
        RivalMode.Broadside=>"W/S sail · A/D rudder · E fire both sides",
        RivalMode.Mines=>"WASD run · E / Click toss ahead · +3 per hit · +1/s solo",
        RivalMode.Pearl=>"A/D slide · E cast · Space reel early · Avoid red",
        RivalMode.Gates=>"W climb · S dive · A/D bank · Fly through rings",
        RivalMode.Barrage=>"W gas · S brake/reverse · A/D steer · Space drift · Mouse look · R center · E item",
        RivalMode.Hurdles=>"Mouse look · WASD move · Space jump"+match.Grabber?.Controls,
        _=>"WASD move  ·  Space jump  ·  E / Click "+Verb
    };
    public string Progress(PartyPlayerState p) => Mode switch {
        RivalMode.Fuse=>RelayProgress(p),
        RivalMode.Barrage=>$"Lap {Math.Min(KartLaps,1+p.Points/(int)Lap)}/{KartLaps} · {(int)(p.Points*100/KartFinish)}%",
        _=>Race ? $"{(int)(p.Points*100/Finish)}%" : $"{p.Points} pts"
    };
    public string Hint(PartyPlayerState p)
    {
        if(Mode==RivalMode.Snowball)
            return p.ShieldUntil>Time.Now ? "Spawn shield • Throw to cancel" : Controls;
        if(Mode==RivalMode.Fuse) return RelayHint(p);
        if(p.StunnedUntil>Time.Now)return $"Stunned  ·  {p.StunnedUntil-Time.Now:0.0}s";
        if(Race)
        {
            int rank=1+match.Combatants.Count(q=>q.Points>p.Points);
            if(Mode==RivalMode.Hurdles)
                return $"#{rank} / {match.Combatants.Count()}   ·   {match.Grabber?.Hint(p,Controls) ?? Controls}";
            if(Mode==RivalMode.Barrage && KartCircuit.Map.Sign(p.ArenaPosition.x) is {} sign)
                return $"#{rank}   ·   {sign}";
            if(Mode==RivalMode.Barrage && p.Drifting)
                return p.DriftReady ? "Release Space for boost" : "Drifting  ·  Hold the turn";
            if(Mode==RivalMode.Barrage && p.Drafting)
                return $"#{rank}   ·   Slipstream";
            if(Mode==RivalMode.Barrage && match.Elapsed>6)
                return $"#{rank} / {match.Combatants.Count()}   ·   Mouse look · R center";
            var prompt=Mode==RivalMode.Barrage ? "W gas · S brake/reverse · A/D steer · Space drift · Mouse look · R center" : Controls;
            return $"#{rank} / {match.Combatants.Count()}   ·   {prompt}";
        }
        if(Mode==RivalMode.Crown)
        {
            string goal=match.Carrier<0 ? "Climb to gold" : match.Carrier==p.Seat ? "Keep the crown" : "E steal";
            string punch=p.PunchReady>Time.Now ? $"Punch {p.PunchReady-Time.Now:0.0}s" : "Click punch";
            return $"{goal}  ·  Hold Space to jump  ·  {punch}";
        }
        if(Mode==RivalMode.Mines)
        {
            string mine=p.DashReady>Time.Now ? $"Reload {p.DashReady-Time.Now:0.0}s" : "E / Click toss";
            return $"Gold +1/s solo  ·  Hit +3  ·  {mine}  ·  Record shifts in {7-(int)match.Elapsed%7}s";
        }
        if(Mode==RivalMode.Pearl) return Controls;
        if(Mode==RivalMode.Broadside && p.Hull==0) return $"Ship sunk!   ·   Returning in {Math.Max(0,RespawnDelay-Time.Now+p.SinkStarted):0.0}s";
        if(Mode==RivalMode.Broadside) return Controls+(p.DashReady>Time.Now?" · Reloading":" · Ready");
        string action=p.DashReady>Time.Now ? $"{Verb} {p.DashReady-Time.Now:0.0}s" : $"E / Click {Verb}";
        string status=Mode switch {
            RivalMode.Hill=>"Hold gold alone",
            RivalMode.Ink=>"Paint by running",
            _=>$"{(int)(100*p.ArenaPosition.x/Finish)}%  ·  Hold W"
        };
        var cpu=match.DummySeat>=0 ? $"   ·   CPU {Progress(match.Seats[match.DummySeat])}" : "";
        return $"{status}   ·   Space jump   ·   {action}{cpu}";
    }
    const float LimitX=216,LimitY=602;
    const int InkSide=9, InkStep=96, InkCorner=InkSide/2*InkStep;
    public const int InkCount=InkSide*InkSide, InkEdge=InkCorner+InkStep/2;
    public static Vector3 Cell(int i)=>new((i/InkSide-InkSide/2)*InkStep,(i%InkSide-InkSide/2)*InkStep,0);
    float unlock,nextTick,think;
    PartyPlayerState[] fighters;
    PartyPlayerState Holder=>fighters.FirstOrDefault(x=>x.Seat==match.Carrier);
    static float Distance(PartyPlayerState p,Vector3 point)=>(point-p.ArenaPosition).Length;

    public override void Prepare()
    {
        fighters=match.Combatants.ToArray();
        if(Mode==RivalMode.Crown) ledges=CrownLayout().ToArray();
        match.Carrier=-1;
        match.Objective=Mode==RivalMode.Crown?Vector3.Up*Summit:Vector3.Zero;
        match.Pickups.Clear();
        for(int i=0;i<(Mode==RivalMode.Pearl?16:Mode==RivalMode.Barrage?KartCircuit.Map.Boxes.Length*4:0);i++) match.Pickups.Add(0);
        match.RelayDeadline=0;
        unlock=nextTick=think=0;
        Spawn(Parkour?390:Mode==RivalMode.Broadside?320:180);
        for(int i=0;i<fighters.Length;i++)
        {
            var p=fighters[i];
            p.DashReady=p.Speed=p.BoostUntil=p.ShieldUntil=p.SpinUntil=p.Lean=p.Hook=p.ActedAt=0;
            p.Gear=p.Cargo=0;
            p.ItemReadyAt=0;
            p.DriftReady=p.Drifting=false;
            p.Kart=default;
            p.Drafting=false;
            p.KartAngle=0;
            p.Casting=p.Braking=false;
            if(Mode==RivalMode.Ink)
            {
                if(p.Seat==match.DummySeat)
                    p.ColorTint=BoardGameManager.Palette.First(c=>c!=match.Players.First().ColorTint);
                p.ArenaPosition=new Vector3(i%2==0?-InkCorner:InkCorner,i is 0 or 3?-InkCorner:InkCorner,0);
                p.Facing=-p.ArenaPosition.Normal;
            }
            else if(Mode==RivalMode.Crown)
            {
                p.ArenaPosition=Spoke(fighters.Length==2?i*2:i,561);
                p.Facing=-p.ArenaPosition.Normal;
            }
            if(Mode==RivalMode.Pearl) { p.ArenaPosition=new Vector3(205, (i-(fighters.Length-1)*.5f)*272,0); p.Facing=-Vector3.Forward; }
            if(Race)
            {
                p.ArenaPosition=new Vector3(0,(i-(fighters.Length-1)*.5f)*(Mode==RivalMode.Barrage?135:78),0);
                if(Mode==RivalMode.Gates) p.ArenaPosition=p.ArenaPosition.WithZ(226);
                p.Facing=Mode==RivalMode.Hurdles?Tangent(Mode,0):Vector3.Forward;
            }
        }
        if(Mode==RivalMode.Ink) for(int i=0;i<InkCount;i++) match.Ink.Add(-1);
        if(Mode==RivalMode.Fuse) StartRelay();
        if(Mode==RivalMode.Snowball) StartSnowball();
    }

    void Give(PartyPlayerState p)
    {
        match.Carrier=p.Seat;
        unlock=Time.Now+.72f;
        match.PlayCue("item");
    }

    void Paint(PartyPlayerState splash=null)
    {
        int changed=0;
        for(int i=0;i<match.Ink.Count;i++)
        {
            var center=Cell(i);
            var p=splash;
            if(splash!=null)
            {
                if(Distance(splash,center)>165) continue;
            }
            else
            {
                // Resolve overlapping footsteps once so a contested tile cannot flip every tick.
                float nearest=68;
                foreach(var q in fighters)
                {
                    if(q.Eliminated || q.JumpHeight>=5) continue;
                    float distance=Distance(q,center);
                    if(distance>nearest) continue;
                    if(distance==nearest && p?.Seat==match.Ink[i]) continue;
                    p=q;
                    nearest=distance;
                }
            }
            if(p==null || match.Ink[i]==p.Seat) continue;
            if(match.Ink[i]>=0) match.Seats[match.Ink[i]].Points--;
            match.Ink[i]=p.Seat;
            p.Points++;
            match.PlayCue("ink",changed++*.015f);
        }
    }

    public void Act(PartyPlayerState p)
    {
        if(p.StunnedUntil>Time.Now || p.DashReady>Time.Now || p.Eliminated || p.Hull==0 || Mode==RivalMode.Gates) return;
        if(Mode==RivalMode.Hurdles) return;
        if(Mode==RivalMode.Fuse){ThrowLarva(p);return;}
        if(Mode!=RivalMode.Crown) p.ActedAt=Time.Now;
        var origin=p.ArenaPosition;
        var dir=p.Facing;
        p.DashReady=Time.Now+1.15f;
        switch(Mode)
        {
            case RivalMode.Barrage: UsePower(p); return;
            case RivalMode.Pearl:
                if(p.Hook==0) p.Casting=true;
                return;
            case RivalMode.Broadside:
                p.DashReady=Time.Now+1.6f;
                var side=Vector3.Cross(Vector3.Up,dir);
                foreach(int sign in new[]{-1,1})
                    for(int i=-1;i<=1;i++) match.Shots.Add(new(p.Seat,origin+dir*i*30,side*sign*580+dir*i*58,Time.Now));
                match.PlayCue("volley");
                return;
            case RivalMode.Mines:
                p.DashReady=Time.Now+1.6f;
                match.Shots.Add(new(p.Seat,MineAim(p),Vector3.Zero,Time.Now));
                match.PlayCue("arm");
                return;
            case RivalMode.Ink:
                Paint(p);
                p.DashReady=Time.Now+2.6f;
                return;
            case RivalMode.Hill:
                p.ShoveHits=0;
                break;
            default:
                var other=fighters.Where(q=>q!=p && !q.Eliminated && Distance(q,origin)<147 && Math.Abs(q.ArenaPosition.z+q.JumpHeight-origin.z-p.JumpHeight)<48 &&
                    q.Seat==match.Carrier)
                    .OrderBy(q=>Distance(q,origin)).FirstOrDefault();
                if(other!=null && Time.Now>=unlock)
                {
                    Give(p);
                    return;
                }
                p.DashReady=Time.Now+.23f;
                return;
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
            if(mines && age<MineFuse) continue;
            if(!mines && Reefs.Any(reef=>(reef-pos).Length<84)){match.Shots.RemoveAt(i);continue;}
            bool hit=false;
            bool damage=false;
            foreach(var q in fighters)
            {
                if(q.Seat==s.Owner || q.JumpHeight>45 || q.Hull==0) continue;
                if(mines ? Distance(q,pos)>MineRadius : !HitsHull(q,pos)) continue;
                hit=true;
                if(!mines)
                {
                    if(q.ShieldUntil>Time.Now) break;
                    q.ShieldUntil=Time.Now+.68f;
                    q.Impulse=s.Velocity.Normal*560;
                    damage=true;
                    if(--q.Hull==0) Sink(q,match.Seats[s.Owner]);
                }
                else
                {
                    var owner=match.Seats[s.Owner];
                    owner.Points+=3;
                    var away=q.ArenaPosition-pos;
                    q.Impulse=(away.Length<1 ? owner.Facing : away.Normal)*1160;
                    Stun(q,.65f);
                }
                if(!mines) break;
            }
            if(mines) match.PlayCue(hit?"mine":"trap");
            else if(damage) match.PlayCue("hull");
            if(mines || hit || age>2.1f || (!Race && (Math.Abs(pos.x)>448 || Math.Abs(pos.y)>788)))
                match.Shots.RemoveAt(i);
        }
    }

    public override bool Step(float dt)
    {
        if(fighters.Any(x=>!x.Occupied && x.Seat!=match.DummySeat)) fighters=match.Combatants.ToArray();
        if(fighters.Length==0) return true;
        if(Mode==RivalMode.Snowball) return SnowStep(dt);
        if(Mode==RivalMode.Fuse && match.RelayWinner>=0) return RelayTick(dt);
        if(Mode==RivalMode.Mines) match.Objective=RecordAt(match.Elapsed);
        if(Mode==RivalMode.Hill)
            match.Objective=new Vector3(104*MathF.Sin(match.Elapsed*1.35f),445*MathF.Sin(match.Elapsed*.57f),0);
        if(match.DummySeat>=0 && Time.Now>=think)
        {
            think=Time.Now+.13f;
            Pilot(match.Seats[match.DummySeat]);
        }
        if(Race) return RaceStep(dt);
        if(Mode==RivalMode.Pearl) return Fish(dt);
        if(Mode==RivalMode.Broadside) return Sail(dt);
        foreach(var p in fighters)
        {
            if(p.Eliminated) continue;
            if(Mode==RivalMode.Fuse)
            {
                if(match.Constricting && p.Seat==match.Carrier) continue;
                var before=p.ArenaPosition;
                bool fleeingCpu=p.Seat==match.DummySeat && p.Seat!=match.Carrier;
                Move(p,fleeingCpu ? RelaySpeed*.78f : RelaySpeed,dt);
                p.ArenaPosition=LarvaRoutes.Slide(before,p.ArenaPosition);
                continue;
            }
            if(Mode==RivalMode.Crown){Traverse(p,dt);continue;}
            bool pushing=Mode==RivalMode.Hill && p.ActedAt>0 && Time.Now-p.ActedAt<.32f;
            Move(p,pushing?72:282,dt);
            var pos=p.ArenaPosition;
            const int inkLimit=InkEdge-24;
            p.ArenaPosition=Mode==RivalMode.Ink
                ? new Vector3(Math.Clamp(pos.x,-inkLimit,inkLimit),Math.Clamp(pos.y,-inkLimit,inkLimit),0)
                : new Vector3(Math.Clamp(pos.x,-LimitX,LimitX),Math.Clamp(pos.y,-LimitY,LimitY),0);
        }
        if(Mode==RivalMode.Crown) ResolvePunches();
        if(Mode==RivalMode.Ink) Paint();
        if(Mode==RivalMode.Hill) ResolveShoves();
        if(Mode==RivalMode.Fuse)return RelayTick(dt);
        Projectiles();
        if(Mode==RivalMode.Crown && Holder==null)
        {
            var pick=fighters.Where(x=>x.StunnedUntil<=Time.Now && x.ArenaPosition.z==Summit && x.JumpHeight<32)
                .OrderBy(x=>Distance(x,match.Objective)).FirstOrDefault();
            if(pick!=null && Distance(pick,match.Objective)<70) Give(pick);
        }
        if(Time.Now>=nextTick)
        {
            nextTick=Time.Now+(Mode==RivalMode.Mines?1f:.5f);
            if(Mode==RivalMode.Mines)
            {
                var onRecord=fighters.Where(p=>p.StunnedUntil<=Time.Now && Distance(p,match.Objective)<=RecordRadius).ToArray();
                if(onRecord.Length==1) onRecord[0].Points++;
            }
            if(Mode==RivalMode.Crown && Holder!=null && Holder.StunnedUntil<=Time.Now) Holder.Points++;
            if(Mode==RivalMode.Hill)
            {
                var inside=fighters.Where(x=>Distance(x,match.Objective)<115 && x.JumpHeight<12 && x.StunnedUntil<=Time.Now).ToArray();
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
