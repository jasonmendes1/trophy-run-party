using System;

public sealed class BumperPlatforms : SurvivalGame
{
    public BumperPlatforms(BoardGameManager match) : base(match) {}
    public override string Name => "Bumper Platforms";
    public override string Goal => "Shove rivals overboard";
    public override string Controls => "WASD to steer  ·  E or left click to dash";
    public const float Cooldown=1.35f;
    public static float Radius(float elapsed) => MathF.Max(35,400-12.3f*elapsed);
    public override void Prepare() => Spawn(192);

    public static void Dash(PartyPlayerState p)
    {
        if(p.Eliminated || p.DashReady>Time.Now) return;
        p.DashReady=Time.Now+Cooldown;
        p.DashHits=0;
        p.Impulse=p.Facing*1020;
    }

    public override bool Step(float dt)
    {
        var fighters=match.Combatants.Where(p=>!p.Eliminated).ToArray();
        float radius=Radius(match.Elapsed);
        foreach(var p in fighters)
        {
            if(!p.Occupied)
            {
                var target=match.Players.First();
                var offset=target.ArenaPosition-p.ArenaPosition;
                p.Steering=(offset.Normal-p.ArenaPosition/450f).Normal;
                p.Facing=offset.Normal;
                p.InputUntil=Time.Now+1;
                if(offset.Length<145 && match.Elapsed>1.3f) Dash(p);
            }
            Move(p,p.Occupied?260:142,dt);
        }
        foreach(var p in fighters)
        foreach(var q in fighters)
        {
            if(p.Seat>=q.Seat) continue;
            var diff=q.ArenaPosition-p.ArenaPosition;
            if(diff.Length>=76) continue;
            var direction=diff.Length<.001f ? Vector3.Forward : diff.Normal;
            var separate=direction*(76-diff.Length)*.5f;
            p.ArenaPosition-=separate;
            q.ArenaPosition+=separate;
            Shove(p,q,direction);
            Shove(q,p,-direction);
        }
        foreach(var p in fighters)
            if(p.ArenaPosition.Length>radius) Eliminate(p);
        return Complete();
    }

    void Shove(PartyPlayerState p,PartyPlayerState q,Vector3 direction)
    {
        if(p.DashReady-Time.Now<Cooldown-.24f || (p.DashHits & (1<<q.Seat))!=0) return;
        p.DashHits|=1<<q.Seat;
        q.Impulse=direction*1660;
        p.Impulse=-direction*185;
        match.PlayCue("swap");
    }
}
