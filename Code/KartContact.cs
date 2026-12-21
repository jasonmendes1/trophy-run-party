using System;
using static System.MathF;

public sealed partial class RivalGame
{
    float nextBumpSound;

    // Solve after driving so even a stationary kart or two touching a rail separate.
    void ResolveKarts()
    {
        for(int pass=0;pass<4;pass++)
        for(int i=0;i<fighters.Length;i++)
        for(int j=i+1;j<fighters.Length;j++)
        {
            var a=fighters[i];
            var b=fighters[j];
            var pa=a.ArenaPosition;
            var pb=b.ArenaPosition;
            var map=KartCircuit.Map;
            if(Abs(IEEERemainder(pa.x-pb.x,Lap))>480) continue;
            if(map.Split(pa.x) && map.Split(pb.x) && (pa.y>KartCircuit.Divider)!=(pb.y>KartCircuit.Divider)) continue;
            var delta=map.Position(pa.x,pa.y)-map.Position(pb.x,pb.y);
            if(Abs(delta.z)>43 || delta.LengthSquared>140*140) continue;

            // Project the two chassis onto both sets of local axes, including drift angles.
            var fa=Rotation.FromYaw(a.KartAngle)*map.Forward(pa.x,pa.y);
            var fb=Rotation.FromYaw(b.KartAngle)*map.Forward(pb.x,pb.y);
            var sa=Vector3.Cross(Vector3.Up,fa);
            var sb=Vector3.Cross(Vector3.Up,fb);
            float depth=float.MaxValue;
            var normal=Vector3.Zero;
            bool Contact(Vector3 axis)
            {
                float extent=KartMotion.Scale*(64*(Abs(Vector3.Dot(fa,axis))+Abs(Vector3.Dot(fb,axis)))
                    +48*(Abs(Vector3.Dot(sa,axis))+Abs(Vector3.Dot(sb,axis))));
                float distance=Vector3.Dot(delta,axis);
                float overlap=extent-Abs(distance);
                if(overlap<=0) return false;
                if(overlap<depth)
                {
                    depth=overlap;
                    normal=distance<0 ? -axis : axis;
                }
                return true;
            }
            if(!Contact(fa) || !Contact(fb) || !Contact(sa) || !Contact(sb)) continue;
            float closing=Vector3.Dot(fb*b.Speed-fa*a.Speed,normal);
            float kick=pass==0 ? Max(0,closing)*.56f : 0;
            Separate(a,normal,depth*.5f,kick);
            Separate(b,-normal,depth*.5f,kick);
            if(kick>78 && Time.Now>nextBumpSound)
            {
                match.PlayCue("kart_hit");
                nextBumpSound=Time.Now+.32f;
            }
        }
    }

    static void Separate(PartyPlayerState p,Vector3 normal,float move,float kick)
    {
        var pos=p.ArenaPosition;
        var map=KartCircuit.Map;
        var road=map.Forward(pos.x,pos.y);
        float side=Vector3.Dot(normal,Vector3.Cross(Vector3.Up,road));
        float scale=KartMotion.RoadScale(pos.x,pos.y,out _,out _);
        pos.x+=Vector3.Dot(normal,road)*move/scale;
        float limit=KartMotion.Wall;
        float low=-limit,high=limit;
        if(map.Split(pos.x))
        {
            if(pos.y>KartCircuit.Divider) low=KartCircuit.Divider+41;
            else high=KartCircuit.Divider-41;
        }
        pos.y=Math.Clamp(pos.y+side*move,low,high);
        p.ArenaPosition=pos;
        if(kick<=0) return;
        p.Speed=Math.Clamp(p.Speed+kick*Vector3.Dot(normal,Rotation.FromYaw(p.KartAngle)*road),
            -KartMotion.ReverseLimit,KartMotion.Turbo);
        p.Kart.Shove(kick*side);
    }
}
