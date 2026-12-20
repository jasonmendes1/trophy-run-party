using System;
using static System.MathF;

public sealed partial class RivalGame
{
    public record struct Ledge(float X,float Y,float Depth,float Width,float Height,bool Round=false)
    {
        public bool Contains(Vector3 point)=>Round
            ? Square(point.x-X)+Square(point.y-Y)<=Square(Width*.5f)
            : Abs(point.x-X)<=Depth/2 && Abs(point.y-Y)<=Width/2;
    }
    public const float StepUp=68, Summit=3*StepUp;
    public static Vector3 Spoke(int i,float radius,float twist=0)
        =>Rotation.FromYaw(45+90*i+twist)*Vector3.Forward*radius;
    public static float Shore(float angle)=>533-102*Cos(angle*4)+19*Cos(angle*8);
    public static IEnumerable<Ledge> Layout(bool fuse)
    {
        if(!fuse)
        {
            for(int i=0;i<4;i++)
            {
                var low=Spoke(i,448);
                var mid=Spoke(i,252,11);
                yield return new(low.x,low.y,154,154,StepUp,true);
                yield return new(mid.x,mid.y,146,146,StepUp*2,true);
            }
            yield return new(0,0,208,208,Summit,true);
            yield break;
        }
        foreach(int s in new[]{-1,1})
        {
            yield return new(s*312,0,126,290,68);
            yield return new(0,s*604,240,126,68);
            foreach(int k in new[]{-1,1})
            {
                yield return new(s*195,k*224,118,132,62);
                yield return new(s*321,k*364,126,145,64);
                yield return new(s*218,k*503,112,112,127);
                yield return new(s*94,k*365,132,108,67);
            }
        }
        yield return new(0,0,174,245,65);
        yield return new(0,0,86,125,124);
    }
    Ledge[] ledges;
    void Traverse(PartyPlayerState p,float dt)
    {
        var old=p.ArenaPosition;
        bool crown=Mode==RivalMode.Crown;
        if(crown && p.JumpHeight==0 && p.VerticalSpeed==0)
        {
            p.LaunchLevel=old.z;
            if(p.LeapUntil>Time.Now)
            {
                p.LeapUntil=0;
                p.VerticalSpeed=560;
                match.PlayCue("hop");
            }
        }
        float start=old.z+p.JumpHeight;
        Move(p,crown?(Holder==p?291:352):RelaySpeed,dt);
        float z=old.z+p.JumpHeight;
        var pos=p.ArenaPosition;
        float reach=Max(z,start)+.5f;
        Vector3 flat=pos.WithZ(0);
        if(crown)
        {
            // Resolve circular faces along their normal, preserving tangential movement.
            // A jump peaks at 98 units. Each tier rises 68, so skipping a tier is impossible.
            foreach(var l in ledges)
            {
                if(reach>=l.Height || !l.Contains(flat)) continue;
                var center=new Vector3(l.X,l.Y,0);
                flat=center+(flat-center).Normal*(l.Width*.5f+.01f);
            }
            float angle=Atan2(flat.y,flat.x);
            float rim=Shore(angle);
            if(flat.Length>rim) flat=flat.Normal*rim;
        }
        else
        {
            float x=Math.Clamp(pos.x,-410,410),y=Math.Clamp(pos.y,-742,742);
            if(TerrainHeight(new Vector3(x,old.y,0))>reach) x=old.x;
            if(TerrainHeight(new Vector3(x,y,0))>reach) y=old.y;
            flat=new Vector3(x,y,0);
        }
        float floor=TerrainHeight(flat);
        p.ArenaPosition=flat.WithZ(floor);
        p.JumpHeight=Max(0,z-floor);
        if(p.JumpHeight<=0 && p.VerticalSpeed<0) p.VerticalSpeed=0;
    }

    float TerrainHeight(Vector3 pos)
    {
        float height=0;
        foreach(var l in ledges) if(l.Contains(pos)) height=Max(height,l.Height);
        return height;
    }

    public static readonly Vector3[] Reefs={new(190,300,0),new(-190,300,0),new(190,-300,0),new(-190,-300,0)};
    public const int FullHull=3;
    public const float RespawnDelay=2.6f;
    static bool HitsHull(PartyPlayerState ship,Vector3 ball)
    {
        var offset=ball-ship.ArenaPosition;
        float along=Vector3.Dot(offset,ship.Facing);
        float across=Vector3.Dot(offset,Vector3.Cross(Vector3.Up,ship.Facing));
        return Square(along/92)+Square(across/59)<=1;
    }

    void Sink(PartyPlayerState victim,PartyPlayerState gunner)
    {
        gunner.Points++;
        victim.SinkStarted=Time.Now;
        victim.Speed=0;
        victim.Steering=victim.Impulse=Vector3.Zero;
        match.PlayCue("splash",.32f);
    }

    void Relaunch(PartyPlayerState ship)
    {
        // Choose the open-water start with the most clearance from current ships.
        float best=-1;
        for(int i=0;i<8;i++)
        {
            var start=Rotation.FromYaw(45*i)*Vector3.Forward*360;
            start=start.WithY(start.y*1.83f);
            float clearance=800;
            foreach(var q in fighters)
                if(q!=ship && q.Hull>0) clearance=Min(clearance,Distance(q,start));
            if(clearance<=best)continue;
            best=clearance;
            ship.ArenaPosition=start;
        }
        ship.Facing=-ship.ArenaPosition.Normal;
        ship.Hull=FullHull;
        ship.DashReady=Time.Now+.35f;
        ship.ShieldUntil=Time.Now+1.25f;
    }

    bool Sail(float dt)
    {
        foreach(var p in fighters)
        {
            if(p.Hull==0)
            {
                if(Time.Now-p.SinkStarted>=RespawnDelay) Relaunch(p);
                continue;
            }
            var stick=p.InputUntil>=Time.Now?p.Steering:Vector3.Zero;
            p.Facing=Rotation.FromYaw(134*stick.y*dt)*p.Facing;
            p.Speed+=(stick.x*242-p.Speed)*dt*2.7f;
            p.Impulse*=Exp(-4*dt);
            var pos=p.ArenaPosition+(p.Facing*p.Speed+p.Impulse)*dt;
            foreach(var reef in Reefs)
                if((pos-reef).Length<134) pos=reef+(pos-reef).Normal*134;
            foreach(var q in fighters)
                if(p!=q && q.Hull>0 && Distance(q,pos)<109) pos=q.ArenaPosition+(pos-q.ArenaPosition).Normal*109;
            p.ArenaPosition=new Vector3(Math.Clamp(pos.x,-415,415),Math.Clamp(pos.y,-741,741),0);
        }
        Projectiles();
        return false;
    }

    public static Vector3 Treasure(int i,float t)
    {
        int row=i/4;
        float u=(i%4*330+row*97+t*(84+row*25))%1320;
        return new Vector3(84-row*102+Sin(i+t*2)*9,(row%2==0?1:-1)*(u-660),0);
    }
    public static int Value(int i)=>i%5==1?-2:i/4+1;
    public static Vector3 HookTip(PartyPlayerState p)=>p.ArenaPosition-Vector3.Forward*(45+p.Hook);
    bool Fish(float dt)
    {
        foreach(var p in fighters)
        {
            p.Facing=-Vector3.Forward;
            if(p.StunnedUntil>Time.Now) continue;
            var pos=p.ArenaPosition;
            var move=p.InputUntil>=Time.Now?p.Steering.y:0;
            p.Running=Abs(move)>.1f;
            p.ArenaPosition=pos.WithY(Math.Clamp(pos.y+move*(p.Hook>0?105:305)*dt,-583,583));
            if(p.Casting)
            {
                p.Hook+=dt*349;
                if(p.Hook>=407) p.Casting=false;
                for(int i=0;i<match.Pickups.Count;i++)
                {
                    if(match.Pickups[i]>Time.Now || (Treasure(i,match.Elapsed)-HookTip(p)).Length>35) continue;
                    match.Pickups[i]=Time.Now+2.25f;
                    p.Cargo=Value(i);
                    p.Casting=false;
                    match.PlayCue(p.Cargo<0?"arm":"item");
                    break;
                }
            }
            else if(p.Hook>0)
            {
                p.Hook=Max(0,p.Hook-dt*(p.Cargo>0?287:522));
                if(p.Hook==0 && p.Cargo!=0)
                {
                    p.Points=Math.Max(0,p.Points+p.Cargo);
                    if(p.Cargo<0)
                    {
                        Stun(p,1f);
                        match.PlayCue("boom");
                    }
                    else match.PlayCue("coin");
                    p.Cargo=0;
                }
            }
        }
        return false;
    }
}
