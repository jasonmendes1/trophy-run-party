using System;
using static System.MathF;

// Host simulation. Heading and travel are angles in radians relative to the road.
internal struct KartMotion
{
    internal float Heading, Travel, Wheel, Speed;
    float yawRate, driftTime, driftSide, bump, draft;
    internal bool InWake;
    internal bool Drafting => draft>.45f;
    internal bool Sliding => driftSide!=0;
    internal bool Charged => driftTime>=.44f && Speed>210;
    internal const float Cruise=700, Turbo=960, Wall=260;

    internal void Hit()
    {
        driftTime=driftSide=yawRate=draft=0;
        Travel*=.4f;
        Heading=Travel;
    }

    internal void Shove(float velocity) => bump=Math.Clamp(bump+velocity,-240,240);

    // The circuit parameter is not distance. An inside line also covers less ground.
    internal static float RoadScale(float x,float y,out float curvature,out float grade)
    {
        var map=KartCircuit.Map;
        var before=map.Position(x-48,y);
        var middle=map.Position(x,y);
        var after=map.Position(x+48,y);
        var incoming=(middle-before).WithZ(0);
        var outgoing=(after-middle).WithZ(0);
        float distance=Max(34,incoming.Length+outgoing.Length);
        curvature=Math.Clamp(2*Vector3.Cross(incoming.Normal,outgoing.Normal).z/distance,-.004f,.004f);
        grade=(after.z-before.z)/distance;
        return distance/96;
    }

    internal float Step(ref float x,ref float y,float pedal,float steer,bool drift,bool boost,bool spinning,float dt)
    {
        float scale=RoadScale(x,y,out float curvature,out float grade);
        bool airborne=KartCircuit.Map.Air(x);
        bool inFork=KartCircuit.Map.Split(x);
        bool bridge=y>KartCircuit.Divider;
        float reward=0;
        if(!Sliding && drift && Speed>250 && Abs(steer)>.3f) driftSide=Sign(steer);
        if(Sliding && (!drift || Speed<175 || pedal<0 || spinning))
        {
            if(!drift && !spinning && pedal>=0 && Charged)
                reward=Min(.9f,.24f+driftTime*.38f);
            driftSide=driftTime=0;
        }

        Wheel+=(steer-Wheel)*(1-Exp(-dt*(steer*Wheel<0?22:14)));
        float lockAngle=Sliding ? .63f*driftSide+.65f*Wheel : Wheel;
        float turn=Min(Speed*.0048f,Sliding?2.65f:2.12f);
        yawRate+=(lockAngle*turn-yawRate)*(1-Exp(-dt*(Sliding?9:16)));

        // Partial road assistance keeps straights forgiving. Tight turns still need steering.
        float roadRate=Speed*Cos(Travel)*curvature;
        float align=Sliding?2.26f:2.6f+1.45f*(1-Abs(Wheel));
        Heading=Math.Clamp(Heading+dt*(yawRate-roadRate*.54f-align*Heading),-1.08f,1.08f);
        float grip=Sliding?5.7f:16;
        float slip=Sliding?driftSide*Math.Clamp(Heading*driftSide,0,.31f):0;
        Travel=Math.Clamp(Travel+dt*((Heading-slip-Travel)*grip-roadRate*.38f),-.96f,.96f);
        if(Sliding && driftSide*Heading>.18f) driftTime+=dt;

        // Keep some speed when pulling out to pass. Turbo overrides the draft.
        bool tow=InWake && pedal>0 && !spinning && !airborne;
        draft+=((tow?1:0)-draft)*(1-Exp(-dt*(tow?4:1.8f)));
        float limit=boost?Turbo:Cruise*(1+.11f*draft);
        float drive=boost?1220:900;
        float accel=pedal<0 ? -1460 : pedal==0 ? -52-Speed*.16f :
            Speed>limit ? (limit-Speed)*3.6f : drive*(1-Square(Speed/limit));
        float scrub=Abs(Travel-Heading)*190+Abs(yawRate)*22;
        Speed=Max(0,Speed+dt*(accel-scrub-145*grade*Min(1,Speed/220)));
        // Carry momentum across the gap, even if the driver brakes at the lip.
        if(airborne)Speed=Max(Speed,540);
        x+=dt*Speed*Cos(Travel)/(scale*Sqrt(1+grade*grade));
        y+=dt*(Speed*Sin(Travel)*(airborne?.28f:1)+bump);
        bump*=Exp(-6*dt);
        float low=-Wall,high=Wall;
        if(KartCircuit.Map.Split(x))
        {
            if(inFork?bridge:y>KartCircuit.Divider)low=KartCircuit.Divider+53;
            else high=KartCircuit.Divider-53;
            if(!inFork)y=Math.Clamp(y,low,high);
        }
        if(y<low || y>high)
        {
            float side=y>high?1:-1;
            y=Math.Clamp(y,low,high);
            float impact=Max(0,side*Sin(Travel));
            Speed*=Exp(-dt*(1.05f+Abs(Wheel)*.95f))*(1-.64f*impact*impact);
            if(impact>.18f) Shove(-side*Speed*impact*.42f);
            Travel=side*Min(0,Travel*side);
            Heading=side*Min(0,Heading*side);
            yawRate=side*Min(0,yawRate*side);
            driftTime=driftSide=reward=0;
        }
        return reward;
    }

    static float Square(float x)=>x*x;
}
