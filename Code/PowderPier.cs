using System;

public enum PierTile { Deck, Bollard, Crate, Boots, Powder, Flood }
public record struct PierCell(PierTile Tile, float Fire=0, float Fuse=0, int Owner=-1);

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public NetList<PierCell> Pier {get;}=new();
    [Sync(SyncFlags.FromHost)] public int PierRound {get;set;}
    [Sync(SyncFlags.FromHost)] public float PierStart {get;set;}
    [Sync(SyncFlags.FromHost)] public float PierBreak {get;set;}
}

public sealed class PowderPier : ActionMinigame
{
    public PowderPier(BoardGameManager match):base(match) {}
    public override string Name=>"Powder Pier";
    public override string Goal=>"Last one standing • 3 rounds • 10 / 7 / 4 / 1 pts";
    public override string Controls=>"WASD move  ·  Space drop bomb  ·  Break crates for boosts";
    public override int Duration=>150;
    public const int Side=11, Count=Side*Side, Size=90;
    const int Mid=Side/2;
    const float Fuse=2.15f;
    public const float FireSeconds=.38f;
    static readonly int[] Directions={1,-1,Side,-Side};
    static readonly int[] Corners={0,Count-1,Side-1,Count-Side};
    sealed class Runner
    {
        public int Goal, Primary, Secondary, Buffered;
        public float HeldUntil, BufferUntil;
    }
    readonly Dictionary<int,Runner> runners=new();
    readonly HashSet<int> bombs=new();
    readonly HashSet<int> blast=new();
    readonly HashSet<int> danger=new();
    PartyPlayerState[] crew;
    int flooded;
    float nextThink;
    NetList<PierCell> Map=>match.Pier;
    public static Vector3 Center(int i)=>new((i/Side-Mid)*Size,(Mid-i%Side)*Size,0);
    static int Cell(PartyPlayerState p)=>(Mid+(int)MathF.Round(p.ArenaPosition.x/Size))*Side+Mid-(int)MathF.Round(p.ArenaPosition.y/Size);
    public static int Ring(int i)=>Mid-Math.Max(Math.Abs(i%Side-Mid),Math.Abs(i/Side-Mid));
    public static float Tide(int ring)=>23+ring*3.5f;
    static int Neighbor(int i,int d)
    {
        int n=i+d;
        return n<0 || n>=Count || Math.Abs(n%Side-i%Side)>1 ? -1 : n;
    }
    bool Open(int i)=>i>=0 && Map[i].Fuse==0 &&
        Map[i].Tile is PierTile.Deck or PierTile.Boots or PierTile.Powder;
    public override void Prepare()
    {
        match.PierRound=0;
        StartRound();
    }
    void StartRound()
    {
        match.PierStart=Time.Now+(match.PierRound==0?PartyMatchController.Countdown:1.6f);
        match.PierRound++;
        match.PierBreak=0;
        flooded=0;
        nextThink=0;
        runners.Clear();
        bombs.Clear();
        Map.Clear();
        // Mirror the cargo layout so every corner has the same escape routes.
        for(int i=0;i<Count;i++)
        {
            int x=Math.Min(i%Side,Side-1-i%Side), y=Math.Min(i/Side,Side-1-i/Side);
            int mirror=y*Side+x;
            var tile=mirror<i ? Map[mirror].Tile :
                x==Mid && y==Mid ? PierTile.Deck :
                x%2==1 && y%2==1 ? PierTile.Bollard :
                x+y<=2 ? PierTile.Deck :
                x+y==3 || Game.Random.Int(0,99)<54 ? PierTile.Crate : PierTile.Deck;
            Map.Add(new PierCell(tile));
        }
        crew=match.Combatants.ToArray();
        for(int i=0;i<crew.Length;i++)
        {
            var p=crew[i];
            p.Eliminated=p.Running=false;
            p.Steering=Vector3.Zero;
            p.LastDelta=p.PierSpeed=0;
            p.PierCapacity=1;
            p.ArenaPosition=Center(Corners[i]);
            p.Facing=-p.ArenaPosition.Normal;
            runners[p.Seat]=new Runner {Goal=Cell(p)};
        }
    }

    public void Drop(PartyPlayerState p)
    {
        if(Time.Now<match.PierStart || match.PierBreak>0 || p.Eliminated) return;
        int i=Cell(p);
        if(!Open(i) || bombs.Count(b=>Map[b].Owner==p.Seat)>=p.PierCapacity) return;
        Map[i]=Map[i] with {Fuse=Time.Now+Fuse,Owner=p.Seat};
        bombs.Add(i);
        match.PlayCue("arm");
    }

    // Stop rays at the first crate. Resolve all chained fuses against the same layout.
    public static void Footprint(NetList<PierCell> map,int origin,HashSet<int> cells)
    {
        cells.Add(origin);
        foreach(int d in Directions)
        {
            int i=origin;
            for(int step=0;step<2;step++)
            {
                i=Neighbor(i,d);
                if(i<0 || map[i].Tile is PierTile.Bollard or PierTile.Flood) break;
                cells.Add(i);
                if(map[i].Tile==PierTile.Crate) break;
            }
        }
    }
    void Explode()
    {
        blast.Clear();
        // One bomb per cell. Remove triggered bombs before the next chain pass.
        while(bombs.Count>0)
        {
            int trigger=-1;
            foreach(int i in bombs)
                if(Map[i].Fuse<=Time.Now || blast.Contains(i)) { trigger=i; break; }
            if(trigger<0) break;
            bombs.Remove(trigger);
            Footprint(Map,trigger,blast);
        }
        if(blast.Count==0) return;
        match.PlayCue("powder_blast");
        foreach(int i in blast)
        {
            var tile=Map[i].Tile;
            if(tile==PierTile.Crate)
                tile=Game.Random.Int(0,9) switch { <3=>PierTile.Boots, <6=>PierTile.Powder, _=>PierTile.Deck };
            Map[i]=new(tile,Time.Now+FireSeconds);
        }
    }

    public void Steer(PartyPlayerState p,int x,int y)
    {
        if(match.PierBreak>0 || !runners.TryGetValue(p.Seat,out var r)) return;
        int a=x*Side, b=-y;
        bool NewPress(int d)=>d!=0 && d!=r.Primary && d!=r.Secondary;
        if(a==0 || NewPress(b) || (b!=0 && r.Primary==b && !NewPress(a))) (a,b)=(b,a);
        if(NewPress(a))
        {
            // Keep a tap through the remainder of one tile, even after key-up.
            r.Buffered=a;
            r.BufferUntil=Time.Now+.26f;
        }
        r.Primary=a;
        r.Secondary=b;
        r.HeldUntil=Time.Now+.32f;
    }

    int Exit(int from,int direction)
    {
        if(direction==0) return -1;
        int next=Neighbor(from,direction);
        return Open(next)?next:-1;
    }

    void Walk(PartyPlayerState p,float dt)
    {
        var r=runners[p.Seat];
        bool cpu=p.Seat==match.DummySeat;
        if(Time.Now>r.HeldUntil) r.Primary=r.Secondary=0;
        if(Time.Now>r.BufferUntil) r.Buffered=0;
        int requested=r.Buffered!=0?r.Buffered:r.Primary;
        int here=Cell(p);
        if(!cpu && requested!=0 && p.ArenaPosition!=Center(r.Goal))
        {
            // Turn back mid-stride or catch a junction we just passed.
            var remaining=Center(r.Goal)-p.ArenaPosition;
            int forward=remaining.x!=0?Math.Sign(remaining.x)*Side:-Math.Sign(remaining.y);
            int behind=Neighbor(r.Goal,-forward);
            if(behind>=0 && (Open(behind) || behind==here) &&
                (requested==-forward || (r.Buffered!=0 && behind==here && Math.Abs(requested)!=Math.Abs(forward) && Exit(behind,requested)>=0)))
            {
                r.Goal=behind;
                if(requested==-forward) r.Buffered=0;
            }
        }
        if(p.ArenaPosition==Center(r.Goal))
        {
            if(cpu)
            {
                if(Time.Now>=nextThink) r.Goal=Pilot(p,r.Goal);
            }
            else
            {
                int next=Exit(r.Goal,requested);
                if(next<0) next=Exit(r.Goal,r.Primary);
                if(next<0) next=Exit(r.Goal,r.Secondary);
                if(next>=0) r.Goal=next;
                r.Buffered=0;
            }
        }
        var delta=Center(r.Goal)-p.ArenaPosition;
        p.Running=delta.Length>.01f;
        if(!p.Running) return;
        p.Facing=delta.Normal;
        float stride=Size*(4.4f+p.PierSpeed*.8f)*dt;
        p.ArenaPosition=delta.Length<=stride ? Center(r.Goal) : p.ArenaPosition+p.Facing*stride;
    }

    int Pilot(PartyPlayerState p,int start)
    {
        nextThink=Time.Now+.1f;
        danger.Clear();
        foreach(int b in bombs) Footprint(Map,b,danger);
        for(int i=0;i<Count;i++)
            if(Time.Now-match.PierStart>Tide(Ring(i))-2) danger.Add(i);
        var rival=crew.FirstOrDefault(q=>q!=p && !q.Eliminated);
        if(rival==null) return start;
        int enemy=Cell(rival);
        if(!danger.Contains(start) && bombs.Count(b=>Map[b].Owner==p.Seat)<p.PierCapacity)
        {
            var shot=new HashSet<int>();
            Footprint(Map,start,shot);
            if(shot.Contains(enemy) || shot.Any(i=>Map[i].Tile==PierTile.Crate))
            {
                shot.ExceptWith(danger);
                danger.UnionWith(shot);
                int exit=Route(start,enemy,true);
                if(exit!=start) { Drop(p); return exit; }
                danger.ExceptWith(shot);
            }
        }
        return Route(start,enemy,danger.Contains(start));
    }

    int Route(int start,int enemy,bool escape)
    {
        var queue=new Queue<(int Cell,int First,int Steps)>();
        var seen=new HashSet<int>{start};
        queue.Enqueue((start,start,0));
        float best=float.MaxValue;
        int move=start;
        while(queue.Count>0)
        {
            var (i,first,steps)=queue.Dequeue();
            if(!danger.Contains(i))
            {
                if(escape) return first;
                float score=steps*.55f+(Center(i)-Center(enemy)).Length/Size;
                if(Map[i].Tile is PierTile.Boots or PierTile.Powder) score-=3;
                if(score<best) { best=score; move=first; }
            }
            if(escape && steps>=7) continue;
            foreach(int d in Directions)
            {
                int n=Neighbor(i,d);
                if(!Open(n) || Map[n].Fire>Time.Now || (!escape && danger.Contains(n)) || !seen.Add(n)) continue;
                queue.Enqueue((n,steps==0?n:first,steps+1));
            }
        }
        return move;
    }

    static void Award(PartyPlayerState p,int place)
    {
        p.LastDelta=place switch {1=>10,2=>7,3=>4,_=>1};
        p.Points+=p.LastDelta;
        p.Running=false;
    }

    public override bool Step(float dt)
    {
        if(match.PierBreak>0)
        {
            if(Time.Now<match.PierBreak) return false;
            if(match.PierRound==3) return true;
            StartRound();
        }
        float age=Time.Now-match.PierStart;
        if(age<0) return false;
        if(flooded<=Mid && age>=Tide(flooded))
        {
            for(int i=0;i<Count;i++)
                if(Ring(i)==flooded) { Map[i]=new(PierTile.Flood); bombs.Remove(i); }
            flooded++;
            match.PlayCue("sizzle");
        }
        Explode();
        foreach(var p in crew)
        {
            if(p.Eliminated) continue;
            if(!p.Occupied && p.Seat!=match.DummySeat) { p.Eliminated=true; continue; }
            Walk(p,dt);
            int i=Cell(p);
            var cell=Map[i];
            if(cell.Fire>Time.Now || cell.Tile==PierTile.Flood)
            {
                p.Eliminated=true;
                p.Running=false;
            }
            else if(cell.Tile is PierTile.Boots or PierTile.Powder)
            {
                if(cell.Tile==PierTile.Boots) p.PierSpeed=Math.Min(3,p.PierSpeed+1);
                else p.PierCapacity=Math.Min(4,p.PierCapacity+1);
                Map[i]=cell with {Tile=PierTile.Deck};
                match.PlayCue("item");
            }
        }
        int alive=crew.Count(p=>!p.Eliminated);
        foreach(var p in crew)
            if(p.Eliminated && p.LastDelta==0) Award(p,alive+1);
        if(alive>1) return false;
        foreach(var p in crew) if(!p.Eliminated) Award(p,1);
        match.PierBreak=Time.Now+2.6f;
        match.PlayCue("result");
        return false;
    }

    public override List<PlayerScore> GetPlacements()=>match.Players.Select(p=>{
        int place=1+match.Combatants.Count(q=>q.Points>p.Points);
        return new PlayerScore(p.Seat,p.Points,place,place switch {1=>20,2=>12,3=>6,_=>3});
    }).ToList();
}
