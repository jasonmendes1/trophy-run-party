using System;

// One host simulation for the Party Table. Runners are seats on the same object,
// so we sweep their world positions instead of querying the shared collider.
public sealed class PlayerGrabber : Component
{
    [Property] public bool EnabledInCurrentMode { get; set; } = true;
    [Property, InputAction] public string GrabAction { get; set; } = "Attack2";
    [Property] public bool AllowEKey { get; set; } = true;
    [Property, Group("Reach")] public float GrabRange { get; set; } = 88;
    [Property, Group("Reach")] public float GrabRadius { get; set; } = 46;
    [Property, Group("Tether")] public float RestDistance { get; set; } = 60;
    [Property, Group("Tether")] public float SpringStrength { get; set; } = 22;
    [Property, Group("Tether")] public float Damping { get; set; } = 3;
    [Property, Group("Tether"), Range(0,1)] public float GrabbedMoveSpeedMultiplier { get; set; } = .55f;
    [Property, Group("Breakaway")] public float BreakDistance { get; set; } = 132;
    [Property, Group("Breakaway")] public float MaxHoldDuration { get; set; } = 2.5f;
    [Property, Group("Breakaway")] public int StrugglePresses { get; set; } = 4;
    [Property, Group("Breakaway")] public float PopImpulse { get; set; } = 205;
    [Property, Group("Breakaway")] public float GrabCooldown { get; set; } = .6f;
    [Property, Group("Props")] public bool AllowProps { get; set; } = true;
    [Property, Group("Props")] public string PropTag { get; set; } = "grabbable";
    [Property, Group("Props")] public float CarryDistance { get; set; } = 76;
    [Property, Group("Props")] public float ThrowSpeed { get; set; } = 440;
    [Property, Group("Feedback")] public SoundEvent GrabStartSound { get; set; }
    [Property, Group("Feedback")] public SoundEvent StruggleSound { get; set; }
    [Property, Group("Feedback")] public SoundEvent PopSound { get; set; }
    // Gameplay callbacks run once on the host. Replicated seat flags drive local poses and HUD.
    [Property, Group("Feedback")] public Action<PartyPlayerState,PartyPlayerState> OnGrabStart { get; set; }
    [Property, Group("Feedback")] public Action<PartyPlayerState,PartyPlayerState> OnGrabBreak { get; set; }
    [Property, Group("Feedback")] public Action<PartyPlayerState,Rigidbody> OnPropGrabbed { get; set; }

    internal bool GrabEnabled => Enabled && EnabledInCurrentMode;
    internal bool Down => GrabEnabled && ((!string.IsNullOrWhiteSpace(GrabAction) && Input.Down(GrabAction)) ||
        (AllowEKey && Input.Keyboard.Down("e")));
    internal string Controls
    {
        get
        {
            if(!GrabEnabled) return "";
            string key=GrabAction switch { "Attack2"=>"RMB", "Attack1"=>"LMB", _=>GrabAction };
            if(AllowEKey) key=string.IsNullOrWhiteSpace(key) ? "E" : $"E / {key}";
            return string.IsNullOrWhiteSpace(key) ? "" : $" · Hold {key} to grab";
        }
    }

    internal string Hint(PartyPlayerState p,string controls)
    {
        if(!GrabEnabled) return controls;
        if(p.GrabberSeat>=0) return $"Pull away or tap Jump  ·  Escape {p.Struggle:0%}";
        if(p.HoldingSeat>=0) return "Holding rival  ·  Release to push off";
        if(p.CarryingProp) return ThrowSpeed>0 ? "Release to throw" : "Release to drop";
        if(p.DashReady>Time.Now) return $"Grab ready in {p.DashReady-Time.Now:0.0}s";
        return p.Reaching ? "Reaching…  ·  Face a nearby rival" : controls;
    }

    static Vector3 Position(PartyPlayerState p) => BoardView.ArenaCenter+
        RivalGame.World(RivalMode.Hurdles,p.ArenaPosition)+Vector3.Up*(40+p.JumpHeight);

    internal float Speed(PartyPlayerState p,float normal) =>
        p.Linked ? normal*Math.Clamp(GrabbedMoveSpeedMultiplier,0,1) : normal;

    // Called only for validated input on the host. A held key cannot build struggle.
    internal bool InputHeld(PartyPlayerState p,bool held,bool jump)
    {
        p.GrabHeld=GrabEnabled && held;
        if(!p.Linked) return false;
        if(jump && p.GrabberSeat>=0 && Time.Now>=p.NextStruggle)
        {
            p.NextStruggle=Time.Now+.115f;
            p.Struggle=Math.Min(1,p.Struggle+1f/Math.Max(1,StrugglePresses));
            Cue(1);
        }
        return true;
    }

    static bool Available(PartyPlayerState p) => !p.Linked && !p.CarryingProp &&
        !p.Eliminated && !p.Falling && p.JumpHeight==0 && p.VerticalSpeed==0 && p.DashReady<=Time.Now;

    float Limit => Math.Max(RestDistance+5,BreakDistance);
    bool InReach(Vector3 offset,Vector3 forward)
    {
        float along=Vector3.Dot(offset,forward);
        if(along<0 || offset.Length>=Limit) return false;
        return (offset-forward*Math.Min(along,Math.Max(0,GrabRange))).Length<=Math.Max(1,GrabRadius);
    }

    internal void Step(PartyPlayerState[] runners,float dt,float runSpeed)
    {
        if(!Networking.IsHost) return;
        foreach(var p in runners)
        {
            bool held=GrabEnabled && p.GrabHeld && p.InputUntil>=Time.Now && !p.Eliminated && !p.Falling;
            if(p.GrabberSeat>=0 && !runners.Any(q=>q.Seat==p.GrabberSeat && q.HoldingSeat==p.Seat))
                p.ClearGrab();
            if(p.HoldingSeat>=0)
            {
                var other=runners.FirstOrDefault(q=>q.Seat==p.HoldingSeat);
                if(other==null || other.GrabberSeat!=p.Seat) { p.ClearGrab(); continue; }
                var delta=Position(other)-Position(p);
                var axis=delta.WithZ(0).Length>.01f ? delta.WithZ(0).Normal : p.Facing;
                if(!held || other.Eliminated || other.Falling || other.Struggle>=.9999f ||
                    Time.Now-p.GrabStarted>=MaxHoldDuration || delta.Length>=Limit)
                {
                    Release(p,other,axis);
                    continue;
                }
                p.Facing=axis;
                // Move() integrates Impulse and drag at the race simulation rate.
                var relative=(other.Steering-p.Steering)*Speed(p,runSpeed)+other.Impulse-p.Impulse;
                float force=(delta.Length-RestDistance)*SpringStrength+Vector3.Dot(relative,axis)*Damping;
                // A sustained sprint away must beat the spring against a stationary
                // holder. Following the runner keeps the tether slack.
                float tensionCap=Vector3.Dot(other.Steering,axis)>.65f ? Speed(p,runSpeed)*1.8f : 3500;
                var impulse=axis*Math.Clamp(force,-3500,tensionCap)*dt;
                p.Impulse+=impulse;
                other.Impulse-=impulse;
                continue;
            }
            if(p.CarryingProp)
            {
                FollowProp(p,held,dt);
                continue;
            }
            p.Reaching=held && Available(p);
            if(!p.Reaching) continue;
            var origin=Position(p);
            PartyPlayerState closest=null;
            float best=Limit;
            foreach(var q in runners)
            {
                if(q==p || !Available(q)) continue;
                var delta=Position(q)-origin;
                if(delta.Length>=best || !InReach(delta,p.Facing)) continue;
                closest=q;
                best=delta.Length;
            }
            if(closest==null)
            {
                if(AllowProps) TryProp(p,runners,origin);
                continue;
            }
            p.HoldingSeat=closest.Seat;
            p.GrabStarted=Time.Now;
            closest.GrabberSeat=p.Seat;
            closest.Reaching=false;
            closest.Struggle=0;
            Cue(0);
            OnGrabStart?.Invoke(p,closest);
        }
    }

    void Release(PartyPlayerState p,PartyPlayerState other,Vector3 axis)
    {
        float pop=Math.Max(0,PopImpulse);
        p.Impulse-=axis*(Vector3.Dot(p.Impulse,axis)+pop);
        other.Impulse+=axis*(pop-Vector3.Dot(other.Impulse,axis));
        p.ClearGrab();
        other.ClearGrab();
        p.DashReady=other.DashReady=Time.Now+Math.Max(0,GrabCooldown);
        Cue(2);
        OnGrabBreak?.Invoke(p,other);
    }

    void TryProp(PartyPlayerState p,PartyPlayerState[] runners,Vector3 origin)
    {
        if(string.IsNullOrWhiteSpace(PropTag)) return;
        float half=Math.Max(0,GrabRange)*.5f;
        Rigidbody best=null;
        float distance=Limit;
        foreach(var obj in Scene.FindInPhysics(new Sphere(origin+p.Facing*half,half+Math.Max(1,GrabRadius))))
        {
            if(!obj.Tags.Has(PropTag)) continue;
            var body=obj.GetComponent<Rigidbody>();
            if(!body.IsValid() || body.IsProxy || !body.MotionEnabled || runners.Any(q=>q.HeldBody==body)) continue;
            var offset=body.WorldPosition-origin;
            if(offset.Length>=distance || !InReach(offset,p.Facing)) continue;
            best=body;
            distance=offset.Length;
        }
        if(!best.IsValid()) return;
        p.HeldBody=best;
        p.CarryingProp=true;
        Cue(0);
        OnPropGrabbed?.Invoke(p,best);
    }

    void FollowProp(PartyPlayerState p,bool held,float dt)
    {
        var body=p.HeldBody;
        if(!body.IsValid() || body.IsProxy || !body.MotionEnabled) { p.ClearGrab(); return; }
        var delta=Position(p)+p.Facing*CarryDistance+Vector3.Up*12-body.WorldPosition;
        if(!held || !AllowProps || delta.Length>Limit)
        {
            if(GrabEnabled && AllowProps && !p.GrabHeld && ThrowSpeed>0)
                body.Velocity=(p.Facing+Vector3.Up*.22f)*ThrowSpeed;
            p.ClearGrab();
            p.DashReady=Time.Now+GrabCooldown;
            Cue(2);
            return;
        }
        body.Velocity+=(delta*180-body.Velocity*22)*dt;
    }

    [Rpc.Broadcast(NetFlags.HostOnly)]
    void Cue(int kind)
    {
        if(Application.IsDedicatedServer) return;
        var sound=kind==0 ? GrabStartSound : kind==1 ? StruggleSound : PopSound;
        if(sound!=null) Sound.Play(sound,CoveAudio.Effects.Target);
        else
        {
            var file=SoundFile.Load($"sounds/cove/{(kind==0?"grab":kind==1?"struggle":"escape")}.wav");
            if(file==null) return;
            var handle=Sound.PlayFile(file);
            if(handle.IsValid()){handle.TargetMixer=CoveAudio.Effects.Target;handle.ListenLocal=true;handle.SpacialBlend=0;handle.DistanceAttenuation=false;}
        }
    }
}
