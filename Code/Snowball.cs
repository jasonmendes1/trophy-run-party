using System;

public sealed partial class BoardGameManager
{
    internal bool SnowView => Phase is TurnPhase.IntroCountdown or TurnPhase.ActiveMatch or TurnPhase.MatchEnded
        && Challenge?.GameMode is RivalGame { Mode:RivalMode.Snowball };
    internal bool SnowLook => SnowView && !MenuOpen && LocalPlayer is { Eliminated:false } && Phase!=TurnPhase.MatchEnded;
    internal float SnowYaw, SnowPitch;
    bool hadSnowLook, sentCrouch;
    float nextSnowInput;

    void UpdateSnowLook()
    {
        if(!SnowLook)
        {
            hadSnowLook=false;
            return;
        }
        if(!hadSnowLook)
        {
            var facing=LocalPlayer.Facing;
            SnowYaw=MathF.Atan2(facing.y,facing.x)*180/MathF.PI;
            SnowPitch=0;
            nextSnowInput=0;
        }
        else
        {
            var look=Input.AnalogLook;
            SnowYaw=(SnowYaw+look.yaw)%360;
            SnowPitch=Math.Clamp(SnowPitch+look.pitch,-72,72);
        }
        hadSnowLook=true;
    }

    void SendSnowInput()
    {
        if(!SnowLook) return;
        bool fire=Input.Pressed("Attack1") || Input.Keyboard.Pressed("e");
        bool jump=Input.Pressed("Jump");
        bool crouch=Input.Down("Duck") || Input.Keyboard.Down("c") || Input.Keyboard.Down("lctrl");
        // Direction changes can reverse a partial crouch without waiting for the input interval.
        if(!fire && !jump && crouch==sentCrouch && Time.Now<nextSnowInput) return;
        sentCrouch=crouch;
        nextSnowInput=Time.Now+.033f;
        int x=(Input.Keyboard.Down("w")?1:0)-(Input.Keyboard.Down("s")?1:0);
        int y=(Input.Keyboard.Down("a")?1:0)-(Input.Keyboard.Down("d")?1:0);
        SnowInput(Round,x,y,(int)(SnowYaw*10),(int)(SnowPitch*10),fire,jump,crouch);
    }

    [Rpc.Host]
    void SnowInput(int round,int x,int y,int yaw,int pitch,bool fire,bool jump,bool crouch)
    {
        if(Phase!=TurnPhase.ActiveMatch || round!=Round ||
            Challenge.GameMode is not RivalGame { Mode:RivalMode.Snowball } game ||
            x is <-1 or >1 || y is <-1 or >1 || pitch is <-720 or >720) return;
        var p=Players.FirstOrDefault(q=>q.PlayerId==Rpc.Caller.Id);
        if(p==null || p.Eliminated) return;
        var turn=Rotation.FromYaw(yaw%3600*.1f);
        p.Facing=turn.Forward;
        p.Steering=turn*new Vector3(x,y,0).Normal;
        p.InputUntil=Time.Now+.2f;
        p.WantsCrouch=crouch;
        if(jump && p.JumpHeight==0 && Time.Now>=p.JumpReady)
        {
            p.VerticalSpeed=440;
            p.JumpReady=Time.Now+.69f;
            PlayCue("hop");
        }
        if(fire) game.ThrowSnow(p,Rotation.From(pitch*.1f,yaw%3600*.1f,0).Forward);
    }

    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    internal void SnowBurst(Vector3 point)
    {
        if(!Application.IsDedicatedServer) GetComponent<BoardView>()?.SnowPuff(point);
    }
}

public sealed partial class RivalGame
{
    public const float GymScale=2f;
    public const float SnowHeight=63;
    const float BodyRadius=14, BallRadius=6;
    const float SnowSpeed=1960, SnowGravity=74;
    public const float SnowDelay=.72f;
    static readonly Vector3[] SnowStarts={
        new(-407,-206,0), new(407,206,0), new(-407,206,0), new(407,-206,0),
        new(0,248,0), new(0,-248,0), new(-455,0,0), new(455,0,0)
    };
    float lastSnowTime;
    public static float DuckAmount(PartyPlayerState p)=>p.SnowDuck*p.SnowDuck*(3-2*p.SnowDuck);
    public static Vector3 SnowEye(PartyPlayerState p)=>p.ArenaPosition+Vector3.Up*(49-24.5f*DuckAmount(p)+p.JumpHeight);
    public static Vector3 SnowAt(ArenaShot shot,float time)
    {
        float t=Math.Max(0,time-shot.Born);
        return shot.Start+shot.Velocity*t-Vector3.Up*(.5f*SnowGravity*t*t);
    }

    void StartSnowball()
    {
        lastSnowTime=Time.Now;
        for(int i=0;i<fighters.Length;i++)
        {
            var p=fighters[i];
            p.ArenaPosition=SnowStarts[i%SnowStarts.Length]*GymScale;
            p.Facing=-p.ArenaPosition.Normal;
            if(p.Seat==match.DummySeat) p.ColorTint=BoardGameManager.Palette.First(c=>c!=match.Players.First().ColorTint);
        }
    }

    void SnowRespawn(PartyPlayerState p)
    {
        var others=fighters.Where(q=>q!=p && !q.Eliminated).ToArray();
        p.ArenaPosition=SnowStarts.Select(s=>s*GymScale).OrderByDescending(s=>others.Select(q=>Distance(q,s)).DefaultIfEmpty(0).Min()).First();
        p.Facing=-p.ArenaPosition.Normal;
        p.Steering=p.Impulse=Vector3.Zero;
        p.WantsCrouch=false;
        p.VerticalSpeed=p.JumpHeight=p.SnowReturn=p.SnowDuck=0;
        p.ShieldUntil=Time.Now+.85f;
        p.Eliminated=false;
    }

    internal void ThrowSnow(PartyPlayerState p,Vector3 direction)
    {
        if(p.Eliminated || p.DashReady>Time.Now) return;
        p.ActedAt=Time.Now;
        p.DashReady=Time.Now+SnowDelay;
        p.ShieldUntil=0;
        match.Shots.Add(new ArenaShot(p.Seat,SnowEye(p),direction*SnowSpeed,Time.Now));
        match.PlayCue("dash");
    }

    void SnowPilot(PartyPlayerState bot)
    {
        var target=fighters.FirstOrDefault(q=>q!=bot && !q.Eliminated);
        if(target==null) return;
        var offset=SnowEye(target)-SnowEye(bot);
        float flight=offset.Length/SnowSpeed;
        bot.Facing=offset.WithZ(0).Normal;
        var side=Rotation.FromYaw(90)*bot.Facing;
        bot.Steering=(side*MathF.Sin(Time.Now*2.7f)+bot.Facing*Math.Clamp((offset.Length-410)/210,-1,1)-bot.ArenaPosition*.0013f).Normal;
        bot.InputUntil=Time.Now+.22f;
        if(Time.Now<bot.DashReady || match.Elapsed<1 || target.ShieldUntil>Time.Now) return;
        var aim=offset+target.Steering*flight*154+Vector3.Up*(.5f*SnowGravity*flight*flight-14);
        ThrowSnow(bot,(aim+side*Game.Random.Float(-37,37)).Normal);
        bot.DashReady=Time.Now+Game.Random.Float(1.05f,1.52f);
    }

    bool SnowStep(float dt)
    {
        float now=Time.Now;
        foreach(var p in fighters)
        {
            if(p.Eliminated && now>=p.SnowReturn) SnowRespawn(p);
            if(p.Eliminated) continue;
            if(p.Seat==match.DummySeat && now>=think)
            {
                think=now+.12f;
                SnowPilot(p);
            }
            float duck=p.WantsCrouch && now<=p.InputUntil ? 1f : 0f;
            p.SnowDuck+=Math.Clamp(duck-p.SnowDuck,-dt*10,dt*10);
            Move(p,313-108*DuckAmount(p),dt);
            foreach(var q in fighters)
            {
                if(q==p || q.Eliminated) continue;
                var d=p.ArenaPosition-q.ArenaPosition;
                if(d.Length<40) p.ArenaPosition+=d.Normal*(40-d.Length)*.5f;
            }
            var at=p.ArenaPosition;
            p.ArenaPosition=new(Math.Clamp(at.x,-494*GymScale,494*GymScale),Math.Clamp(at.y,-292*GymScale,292*GymScale),0);
        }
        // Sweep every flight segment once, even when a server frame spans several movement steps.
        if(now<=lastSnowTime) return false;
        for(int i=match.Shots.Count-1;i>=0;i--)
        {
            var shot=match.Shots[i];
            var owner=match.Seats[shot.Owner];
            if(!owner.Occupied && owner.Seat!=match.DummySeat) { match.Shots.RemoveAt(i); continue; }
            var start=SnowAt(shot,lastSnowTime);
            var end=SnowAt(shot,now);
            var ray=end-start;
            float lengthSq=Math.Max(.0001f,Vector3.Dot(ray,ray));
            float first=2;
            PartyPlayerState hit=null;
            foreach(var q in fighters)
            {
                if(q==owner || q.Eliminated || q.ShieldUntil>now) continue;
                // Lower all three collision spheres with the animated torso.
                float top=SnowHeight-BodyRadius-30*DuckAmount(q);
                for(int part=0;part<3;part++)
                {
                    float height=BodyRadius+(top-BodyRadius)*part*.5f;
                    var center=q.ArenaPosition+Vector3.Up*(q.JumpHeight+height);
                    float u=Math.Clamp(Vector3.Dot(center-start,ray)/lengthSq,0,1);
                    if(u<first && (start+ray*u-center).Length<=BodyRadius+BallRadius) { first=u; hit=q; }
                }
            }
            if(hit!=null)
            {
                owner.Points++;
                owner.SnowScored=now;
                hit.Eliminated=true;
                hit.Running=false;
                hit.SnowReturn=now+3;
                match.SnowBurst(start+ray*first);
                match.PlayCue("ink");
            }
            else if(Math.Abs(end.x)<552*GymScale && Math.Abs(end.y)<334*GymScale && end.z>5 && end.z<340*GymScale && now-shot.Born<1.6f) continue;
            else match.SnowBurst(end.WithZ(Math.Max(6,end.z)));
            match.Shots.RemoveAt(i);
        }
        lastSnowTime=now;
        return false;
    }
}
