using System;
using static System.MathF;

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int HuntedSeat {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public Vector3 LarvaDirection {get;set;}
    [Sync(SyncFlags.FromHost)] public float ThrownAt {get;set;}
    [Sync(SyncFlags.FromHost)] public float SqueezeStart {get;set;}
    [Sync(SyncFlags.FromHost)] public int RelayRound {get;set;}
    [Sync(SyncFlags.FromHost)] public int RelayWinner {get;set;}=-1;
    public bool Constricting => SqueezeStart>0 && Phase==TurnPhase.ActiveMatch
        && Challenge?.GameMode is RivalGame { Mode:RivalMode.Fuse };
}

public sealed partial class RivalGame
{
    public const float RelaySpeed=170, LarvaLifetime=30, SqueezeTime=1.65f;
    public const int RelayRounds=3;
    internal const float LaunchTime=.38f;
    const float LaunchSpeed=660;
    const float PursuitSpeed=RelaySpeed*1.24f;
    float finishAt;
    int startingCarrier;
    Vector3 throwOrigin;
    Vector3? landing;

    void StartRelay(int round=1)
    {
        match.RelayRound=round;
        match.RelayWinner=-1;
        match.RelayDeadline=0;
        match.HuntedSeat=-1;
        finishAt=match.SqueezeStart=match.ThrownAt=0;
        landing=null;
        match.LarvaDirection=Vector3.Forward;
        if(round==1) startingCarrier=Game.Random.Int(0,fighters.Length-1);
        match.Carrier=fighters[(startingCarrier+round-1)%fighters.Length].Seat;
        for(int i=0;i<fighters.Length;i++)
        {
            var p=fighters[i];
            p.Eliminated=p.Running=false;
            p.StunnedUntil=p.DashReady=p.ActedAt=0;
            p.Impulse=p.Steering=Vector3.Zero;
            p.TurnInput=0;
            p.JumpHeight=p.VerticalSpeed=0;
            p.ArenaPosition=LarvaRoutes.Spawn(i,fighters.Length,round);
            p.Facing=p.ArenaPosition.x<0?Vector3.Forward:-Vector3.Forward;
        }
        match.Objective=Holder.ArenaPosition;
    }

    void Latch(PartyPlayerState p)
    {
        match.Carrier=p.Seat;
        match.HuntedSeat=-1;
        match.ThrownAt=0;
        match.Objective=p.ArenaPosition;
        unlock=Time.Now+.65f;
        p.DashReady=unlock;
        match.PlayCue("arm");
    }

    PartyPlayerState ClosestRoute(Vector3 point,out Vector3 next,PartyPlayerState exclude=null)
    {
        PartyPlayerState best=null;
        float range=float.PositiveInfinity;
        next=point;
        foreach(var q in fighters)
        {
            if(q.Eliminated || q==exclude) continue;
            float length=LarvaRoutes.Map.Route(point,q.ArenaPosition,out var step);
            if(length>=range) continue;
            range=length;
            best=q;
            next=step;
        }
        return best;
    }

    Vector3 RelaySteering(PartyPlayerState bot)
    {
        var pos=bot.ArenaPosition;
        var carrier=Holder;
        var target=carrier==bot?ClosestRoute(pos,out _,bot)?.ArenaPosition:carrier?.ArenaPosition;
        var goal=target??match.Objective;
        float best=float.NegativeInfinity;
        var steering=Vector3.Zero;
        for(int i=0;i<16;i++)
        {
            var dir=Rotation.FromYaw(i*22.5f)*Vector3.Forward;
            var end=pos;
            for(int step=1;step<=5;step++)
            {
                var sample=pos+dir*(step*24);
                if(Abs(sample.x)>=LarvaRoutes.EdgeX-LarvaRoutes.Runner ||
                   Abs(sample.y)>=LarvaRoutes.EdgeY-LarvaRoutes.Runner ||
                   !LarvaRoutes.Clear(pos,sample,LarvaRoutes.Runner)) break;
                end=sample;
            }
            if((end-pos).Length<1)continue;
            float distance=LarvaRoutes.Map.Route(end,goal,out _);
            float score=(carrier==bot?-distance:distance)+Vector3.Dot(dir,bot.Facing)*18;
            if(score<=best)continue;
            best=score;
            steering=dir;
        }
        return steering;
    }

    void ThrowLarva(PartyPlayerState p)
    {
        if(p!=Holder || match.RelayDeadline<=Time.Now || Time.Now<unlock)return;
        var direction=p.Facing.WithZ(0).Normal;
        if(direction.Length<.01f) return;
        throwOrigin=p.ArenaPosition.WithZ(0);
        landing=LarvaRoutes.Sweep(throwOrigin,direction*(LaunchSpeed*LaunchTime),LarvaRoutes.Worm);
        match.HuntedSeat=-1;
        match.Carrier=-1;
        match.ThrownAt=p.ActedAt=Time.Now;
        match.Objective=throwOrigin;
        match.LarvaDirection=direction;
        match.PlayCue("hop");
    }

    PartyPlayerState Chase(float dt)
    {
        if(landing is Vector3 end)
        {
            float age=Max(0,Time.Now-match.ThrownAt);
            var flight=end-throwOrigin;
            match.Objective=throwOrigin+flight.Normal*Min(flight.Length,age*LaunchSpeed);
            if(age<LaunchTime) return null;
            match.Objective=end;
            landing=null;
            dt=Min(dt,age-LaunchTime);
        }
        // Everyone, including the thrower, competes by walking distance from the landing.
        var pos=match.Objective.WithZ(0);
        var prey=ClosestRoute(pos,out var next);
        match.HuntedSeat=prey?.Seat??-1;
        var delta=next-pos;
        if(delta.Length>.001f) match.LarvaDirection=delta.Normal;
        float stride=PursuitSpeed*dt;
        var moved=delta.Length<=stride ? next : pos+delta.Normal*stride;
        match.Objective=moved;
        if(prey==null || (moved-prey.ArenaPosition).Length>36 ||
            !LarvaRoutes.Clear(moved,prey.ArenaPosition)) return null;
        Latch(prey);
        return prey;
    }

    bool RelayTick(float dt)
    {
        int survivors=0;
        PartyPlayerState last=null;
        foreach(var p in fighters) if(!p.Eliminated){last=p;survivors++;}
        if(survivors<=1)
        {
            if(last==null)return true;
            if(match.RelayWinner<0)
            {
                last.Points++;
                last.Running=false;
                match.RelayWinner=last.Seat;
                match.Carrier=match.HuntedSeat=-1;
                match.SqueezeStart=match.ThrownAt=match.RelayDeadline=0;
                finishAt=Time.Now+2.6f;
                match.PlayCue("result");
            }
            if(fighters.Length<2)return true;
            if(Time.Now<finishAt)return false;
            if(match.RelayRound>=RelayRounds)return true;
            StartRelay(match.RelayRound+1);
            return false;
        }
        if(match.RelayDeadline==0)
        {
            match.RelayDeadline=Time.Now+LarvaLifetime;
            Latch(Holder??last);
        }
        var carrier=Holder;
        if(carrier==null)
        {
            match.SqueezeStart=0;
            match.Carrier=-1;
            carrier=Chase(dt);
            if(carrier==null) return false;
        }
        match.Objective=carrier.ArenaPosition;
        if(Time.Now<match.RelayDeadline) return false;

        if(match.SqueezeStart==0)
        {
            match.SqueezeStart=Time.Now;
            carrier.StunnedUntil=Time.Now+SqueezeTime;
            carrier.DashReady=carrier.StunnedUntil;
            carrier.Steering=carrier.Impulse=Vector3.Zero;
            carrier.Running=false;
            match.PlayCue("struggle");
            match.PlayCue("grab",.71f);
            return false;
        }
        if(Time.Now-match.SqueezeStart<SqueezeTime) return false;

        carrier.Eliminated=true;
        match.SqueezeStart=match.ThrownAt=0;
        match.RelayBurst(match.Objective,0);
        match.PlayCue("pellets");
        match.PlayCue("ink",.09f);
        match.Carrier=match.HuntedSeat=-1;
        if(survivors==2)return false;
        // The next worm crawls out of the burst instead of teleporting to a new carrier.
        match.RelayDeadline=Time.Now+LarvaLifetime;
        return false;
    }

    string RelayProgress(PartyPlayerState p)
    {
        string wins=p.Points==1?"1 WIN":$"{p.Points} WINS";
        if(match.Phase!=TurnPhase.ActiveMatch || match.RelayWinner>=0)return wins;
        string state=p.Eliminated?"OUT":p.Seat==match.Carrier?"ATTACHED":p.Seat==match.HuntedSeat?"HUNTED":"SAFE";
        return $"{wins} · {state}";
    }

    public string RelayHint(PartyPlayerState me)
    {
        if(match.Constricting) return match.Carrier==me.Seat?"Caught in the coils!":"The worm is squeezing "+(match.Carrier<0?"its prey":match.Carrier==match.DummySeat?"the CPU":match.Seats[match.Carrier].DisplayName);
        if(match.Carrier==me.Seat) return me.DashReady>Time.Now?"Attached!   ·   Get ready to throw":"Face your target   ·   E / Click throw   ·   Closest player gets chased";
        if(match.HuntedSeat==me.Seat) return "It’s chasing you!   ·   WASD run";
        if(match.DummySeat>=0 && match.HuntedSeat==match.DummySeat) return "Chasing the CPU!   ·   Keep your distance";
        if(match.DummySeat>=0 && match.Carrier==match.DummySeat) return "CPU has the worm!   ·   WASD run";
        return match.Carrier<0?"Keep clear of the worm":"Stay away from the carrier   ·   WASD move";
    }
}
