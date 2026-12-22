using System;

public sealed partial class RivalGame
{
    public const float FallSeconds=.3f;
    static void Stun(PartyPlayerState p,float seconds)
    {
        p.StunnedUntil=Time.Now+seconds;
        p.Casting=p.Running=false;
        p.Steering=Vector3.Zero;
        p.InputUntil=p.ActedAt=0;
        p.TurnInput=0;
    }

    // Same scale and facing convention as BoardView. The strike follows the
    // animated limb, while the receiving torso is a small vertical capsule.
    static readonly float[] TorsoRadii={17,16,17,18};
    static readonly float[] ModelSpan={271.435f,278.047f,251.31f,244.75f};
    static Vector3 BodyOrigin(PartyPlayerState p)=>p.ArenaPosition+
        Vector3.Up*(5+p.JumpHeight)+p.Facing*5.39f;

    static bool Touches(PartyPlayerState attacker,PartyPlayerState other,float sample)
    {
        var direction=attacker.Facing;
        if(Vector3.Dot(other.ArenaPosition-attacker.ArenaPosition,direction)<=0)return false;
        int k=Math.Min(4,(int)sample);
        var tips=ShoveTips[attacker.Character];
        var r=Rotation.LookAt(direction)*Rotation.FromPitch(-12);
        var offset=BodyOrigin(attacker)-BodyOrigin(other);
        float radius=TorsoRadii[other.Character];
        for(int side=0;side<2;side++)
        {
            int n=k*2+side;
            var tip=Vector3.Lerp(tips[n],tips[n+2],sample-k);
            var delta=offset+r*(tip*(77/ModelSpan[attacker.Character]));
            float height=other.Character==1?34:43;
            delta.z-=Math.Clamp(delta.z,radius,height);
            if(delta.Length<=radius)return true;
        }
        return false;
    }

    void ResolveShoves()
    {
        foreach(var p in fighters)
        {
            if(p.ActedAt<=0 || p.StunnedUntil>Time.Now)continue;
            float sample=(Time.Now-p.ActedAt)*30-4;
            if(sample<0 || sample>5) continue;
            foreach(var q in fighters)
            {
                if(q==p || q.StunnedUntil>Time.Now || (p.ShoveHits&(1<<q.Seat))!=0)continue;
                if(!Touches(p,q,sample))continue;
                p.ShoveHits|=1<<q.Seat;
                var away=(q.ArenaPosition-p.ArenaPosition).Normal;
                q.Impulse=away*1320;
                q.Facing=-away;
                Stun(q,FallSeconds);
                match.PlayCue("land");
            }
        }
    }
}
