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
    internal const float Scale=.69f;
    internal const float Cruise=700, Turbo=960, ReverseLimit=245, Wall=278;

    internal void Hit()
    {
        driftTime=driftSide=yawRate=draft=0;
        Travel=Heading;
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

    internal float PilotSteer(float x,float y,float lane)
    {
        RoadScale(x+140,y,out float curve,out _);
        float desired=Atan2(lane-y,330);
        float error=IEEERemainder(desired-Heading,Tau);
        return Math.Clamp(error*1.95f+curve*Speed*.47f,-1,1);
    }

    internal float Step(ref float x,ref float y,float pedal,float steer,bool drift,bool boost,bool spinning,float dt)
    {
        float scale=RoadScale(x,y,out _,out float grade);
        var forward=KartCircuit.Map.Forward(x,y);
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
        // Steering changes world heading. Keep enough lock to turn away from a barrier at rest.
        bool reverse=Speed<0 || (Speed==0 && pedal<0);
        float turn=Min(Abs(Speed)*.0048f,Sliding?2.65f:2.12f);
        if(reverse) turn=-Min(1.6f,Abs(Speed)*.007f);
        else if(pedal>0) turn=Max(turn,1.35f);
        float targetYaw=Wheel*turn*(airborne?.72f:1);
        yawRate+=(targetYaw-yawRate)*(1-Exp(-dt*(Sliding?11:21)));
        Heading+=yawRate*dt;
        float grip=Sliding?5.7f:16;
        float slip=Sliding?driftSide*.26f:0;
        if(airborne) grip=6;
        Travel+=IEEERemainder(Heading-slip-Travel,Tau)*(1-Exp(-grip*dt));
        if(Sliding && driftSide*yawRate>.6f) driftTime+=dt;
        // Keep some speed when pulling out to pass. Turbo overrides the draft.
        bool tow=InWake && pedal>0 && !spinning && !airborne;
        draft+=((tow?1:0)-draft)*(1-Exp(-dt*(tow?4:1.8f)));
        float limit=boost?Turbo:Cruise*(1+.11f*draft);
        float drive=boost?1220:900;
        float accel=pedal<0 ? -1460 : pedal==0 ? -52-Speed*.16f :
            Speed>limit ? (limit-Speed)*3.6f : drive*(1-Square(Speed/limit));
        float scrub=Abs(IEEERemainder(Travel-Heading,Tau))*190+Abs(yawRate)*22;
        // Retain air control and allow recovery after clipping a jump barrier.
        if(airborne && Speed>250) accel*=.25f;
        // Brake to zero before changing direction. Reverse has its own gearing and no turbo.
        float slope=145*grade*Cos(Travel)*Min(1,Abs(Speed)/220);
        if(reverse)
        {
            float reverseAccel=pedal<0 ? -620*(1-Square(Speed/ReverseLimit)) : pedal>0 ? 1460 : 360;
            Speed=Math.Clamp(Speed+dt*(reverseAccel+scrub-slope),-ReverseLimit,0);
        }
        else Speed=Max(0,Speed+dt*(accel-scrub-slope));
        float previous=x;
        x+=dt*Speed*Cos(Travel)/(scale*Sqrt(1+grade*grade));
        y+=dt*(Speed*Sin(Travel)+bump);
        bump*=Exp(-6*dt);
        float low=-Wall,high=Wall;
        if(KartCircuit.Map.Split(x))
        {
            if(inFork?bridge:y>KartCircuit.Divider)low=KartCircuit.Divider+41;
            else high=KartCircuit.Divider-41;
            if(!inFork)y=Math.Clamp(y,low,high);
        }
        if(y<low || y>high)
        {
            float side=y>high?1:-1;
            y=Math.Clamp(y,low,high);
            float impact=Max(0,side*Sign(Speed)*Sin(Travel));
            // A glancing scrape costs speed. Driving into the rail stops progress until steered away.
            if(impact>.32f)
            {
                if(Abs(Speed)>200) Shove(-side*Abs(Speed)*impact*.42f);
                Speed=0;
                x=previous;
            }
            else Speed*=Exp(-dt*(1.05f+impact*16));
            driftTime=driftSide=reward=0;
        }
        // Change the frame of reference, preserving both world angles through every bend.
        var next=KartCircuit.Map.Forward(x,y);
        float bend=Atan2(Vector3.Cross(forward,next).z,forward.x*next.x+forward.y*next.y);
        Heading=IEEERemainder(Heading-bend,Tau);
        Travel=IEEERemainder(Travel-bend,Tau);
        return reward;
    }

    static float Square(float x)=>x*x;
}
