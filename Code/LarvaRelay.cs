using System;
using static System.MathF;

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int HuntedSeat {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public Vector3 LarvaDirection {get;set;}
    [Sync(SyncFlags.FromHost)] public float ThrownAt {get;set;}
}

public sealed partial class RivalGame
{
    public const float RelaySpeed=170, LarvaLifetime=30;
    const float PursuitSpeed=RelaySpeed*1.2f;
    LarvaRoutes routes;
    const float LaunchTime=.42f;
    float finishAt;
    float releaseHeight;

    void StartRelay()
    {
        routes=new LarvaRoutes(TerrainHeight);
        match.HuntedSeat=-1;
        finishAt=0;
        match.ThrownAt=0;
        match.LarvaDirection=Vector3.Forward;
        match.Carrier=fighters[Game.Random.Int(0,fighters.Length-1)].Seat;
    }

    void Latch(PartyPlayerState p)
    {
        match.Carrier=p.Seat;
        match.HuntedSeat=-1;
        match.Objective=p.ArenaPosition+Vector3.Up*p.JumpHeight;
        unlock=Time.Now+.65f;
        p.DashReady=unlock;
        match.PlayCue("arm");
    }

    PartyPlayerState NearestLiving(Vector3 point,int exclude=-1)
    {
        PartyPlayerState best=null;
        float range=float.MaxValue;
        foreach(var q in fighters)
        {
            if(q.Eliminated || q.Seat==exclude)continue;
            var delta=q.ArenaPosition+Vector3.Up*q.JumpHeight-point;
            if(delta.Length>=range)continue;
            range=delta.Length;
            best=q;
        }
        return best;
    }

    void ThrowLarva(PartyPlayerState p)
    {
        if(p!=Holder || match.RelayDeadline<=Time.Now || Time.Now<unlock)return;
        var origin=p.ArenaPosition+Vector3.Up*p.JumpHeight;
        var prey=NearestLiving(origin,p.Seat);
        if(prey==null)return;
        // Launch toward the closest rival. Once loose, the worm has no owner immunity.
        match.HuntedSeat=-1;
        match.Carrier=-1;
        match.ThrownAt=p.ActedAt=Time.Now;
        match.Objective=origin;
        releaseHeight=origin.z;
        match.LarvaDirection=(prey.ArenaPosition-origin).WithZ(0).Normal;
        routes.Reset();
        match.PlayCue("hop");
    }

    bool RelayTick(float dt)
    {
        int survivors=0;
        PartyPlayerState last=null;
        foreach(var p in fighters) if(!p.Eliminated){last=p;survivors++;}
        if(survivors<=1)
        {
            if(finishAt>Time.Now)return false;
            if(last!=null)last.Points=100;
            match.Carrier=match.HuntedSeat=-1;
            return true;
        }
        if(match.RelayDeadline==0)
        {
            match.RelayDeadline=Time.Now+LarvaLifetime;
            Latch(Holder??last);
        }
        var carrier=Holder;
        if(carrier==null)
        {
            match.Carrier=-1;
            float age=Time.Now-match.ThrownAt;
            var pos=match.Objective.WithZ(0);
            if(age<LaunchTime && match.ThrownAt>0)
            {
                var flight=pos+match.LarvaDirection*(620*dt);
                flight=new Vector3(Math.Clamp(flight.x,-410,410),Math.Clamp(flight.y,-740,740),0);
                float t=Math.Clamp(age/LaunchTime,0,1);
                float floor=TerrainHeight(flight);
                match.Objective=flight.WithZ(Max(floor,releaseHeight*(1-t)+floor*t+89*Sin(t*PI)));
                return false;
            }
            var prey=NearestLiving(match.Objective)??last;
            if(match.HuntedSeat!=prey.Seat)
            {
                match.HuntedSeat=prey.Seat;
                routes.Reset();
            }
            var target=prey.ArenaPosition.WithZ(0);
            var next=routes.Advance(pos,target,PursuitSpeed*dt);
            if((next-pos).Length>.001f) match.LarvaDirection=(next-pos).Normal;
            float ground=TerrainHeight(next);
            match.Objective=next.WithZ(ground);
            if((next-target).Length>41 || Abs(prey.ArenaPosition.z+prey.JumpHeight-ground)>48)
                return false;
            carrier=prey;
            Latch(prey);
        }
        match.Objective=carrier.ArenaPosition+Vector3.Up*carrier.JumpHeight;
        if(Time.Now<match.RelayDeadline)return false;
        carrier.Eliminated=true;
        carrier.Running=false;
        carrier.Points=fighters.Length-survivors+2;
        match.ThrownAt=0;
        match.RelayBurst(match.Objective,carrier.ArenaPosition.z);
        match.PlayCue("pellets");
        match.PlayCue("ink",.09f);
        match.Carrier=match.HuntedSeat=-1;
        var live=fighters.Where(q=>!q.Eliminated).ToArray();
        if(live.Length==1){live[0].Points=100;finishAt=Time.Now+.8f;return false;}
        match.RelayDeadline=Time.Now+LarvaLifetime;
        Latch(NearestLiving(match.Objective)??live[0]);
        return false;
    }

    public string RelayHint(PartyPlayerState me)
    {
        if(match.Carrier==me.Seat) return me.DashReady>Time.Now?"Attached!   ·   Get ready to throw":"Attached!   ·   E / Click throw • It can chase you too";
        if(match.HuntedSeat==me.Seat) return "It’s chasing you!   ·   WASD run";
        return match.Carrier<0?"Keep clear of the maggot":"Stay away from the carrier   ·   WASD move";
    }
}

// A* over the same height field the players use. The larva can climb every face,
// but pays for vertical travel, so running around a tower is often quicker.
internal sealed class LarvaRoutes
{
    const int Width=42,Height=75,Count=Width*Height;
    readonly float[] elevation=new float[Count],cost=new float[Count];
    readonly int[] parent=new int[Count];
    readonly PriorityQueue<int,float> open=new();
    readonly List<Vector3> waypoints=new();
    int goal=-1;
    float nextPlan;
    static Vector3 Point(int i)=>new((i%Width)*20-410,(i/Width)*20-740,0);
    static int Cell(Vector3 p)=>Math.Clamp((int)Round((p.x+410)/20),0,Width-1)
        +Width*Math.Clamp((int)Round((p.y+740)/20),0,Height-1);
    public LarvaRoutes(Func<Vector3,float> ground)
    {
        for(int i=0;i<Count;i++)elevation[i]=ground(Point(i));
    }
    public void Reset(){goal=-1;nextPlan=0;waypoints.Clear();}

    void Plan(int start,int end)
    {
        goal=end;
        nextPlan=Time.Now+.12f;
        waypoints.Clear();
        Array.Fill(cost,float.PositiveInfinity);
        cost[start]=0;
        open.Clear();
        open.Enqueue(start,0);
        var target=Point(end);
        while(open.Count>0)
        {
            int node=open.Dequeue();
            if(node==end)break;
            int x=node%Width,y=node/Width;
            for(int dy=-1;dy<=1;dy++)
            for(int dx=-1;dx<=1;dx++)
            {
                if((dx==0 && dy==0) || x+dx<0 || x+dx>=Width || y+dy<0 || y+dy>=Height)continue;
                int child=node+dx+dy*Width;
                bool diagonal=dx!=0 && dy!=0;
                float climb=Abs(elevation[node]-elevation[child]);
                if(diagonal)
                {
                    float corner=Min(Abs(elevation[node]-elevation[node+dx]),Abs(elevation[node]-elevation[node+dy*Width]));
                    climb=Max(climb,corner);
                }
                float total=cost[node]+(diagonal?28.285f:20f)+climb*.61f;
                if(total>=cost[child])continue;
                cost[child]=total;
                parent[child]=node;
                open.Enqueue(child,total+(target-Point(child)).Length);
            }
        }
        for(int n=end;n!=start;n=parent[n])waypoints.Add(Point(n));
    }

    public Vector3 Advance(Vector3 pos,Vector3 target,float distance)
    {
        int end=Cell(target);
        if(goal<0 || (goal!=end && Time.Now>=nextPlan))Plan(Cell(pos),end);
        while(waypoints.Count>0 && (waypoints[^1]-pos).Length<3)waypoints.RemoveAt(waypoints.Count-1);
        var aim=waypoints.Count<=1?target:waypoints[^1];
        var delta=aim-pos;
        return delta.Length<=distance?aim:pos+delta.Normal*distance;
    }
}
