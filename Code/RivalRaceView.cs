using System;
using static System.MathF;

public sealed partial class BoardView
{
    PartyPlayerState kartDriver;
    Vector3 kartPosition;
    float originalFov, chaseAngle, chaseSpeed;

    void ResetKartCamera()
    {
        if(originalFov>0 && ViewCamera.IsValid())ViewCamera.FieldOfView=originalFov;
        originalFov=0;
        kartDriver=null;
    }

    void UpdateKartView()
    {
        if(!match.InArena || OnPodium || match.Challenge.GameMode is not RivalGame { Mode:RivalMode.Barrage })
        {
            ResetKartCamera();
            return;
        }
        var driver=match.LocalPlayer??match.Players.FirstOrDefault();
        if(driver==null){ResetKartCamera();return;}
        if(originalFov==0)originalFov=ViewCamera.FieldOfView;
        var current=driver.ArenaPosition;
        bool reset=kartDriver!=driver || (current-kartPosition).Length>550;
        kartDriver=driver;
        float follow=reset?1:1-Exp(-9*Time.Delta);
        var road=KartCircuit.Map.Forward(current.x,current.y);
        float yaw=Atan2(road.y,road.x)*180/PI+driver.KartAngle;
        chaseAngle=IEEERemainder(chaseAngle+IEEERemainder(yaw-chaseAngle,360)*follow,360);
        chaseSpeed+=(Abs(driver.Speed)/KartMotion.Cruise-chaseSpeed)*follow;
        // Interpolate the driver's network position once for both the mesh and pivot.
        kartPosition=reset?current:Vector3.Lerp(kartPosition,current,1-Exp(-32*Time.Delta));
    }

    Vector3 RacePosition(PartyPlayerState p)=>p==kartDriver?kartPosition:p.ArenaPosition;

    void KartCamera()
    {
        var pivot=RivalGame.World(RivalMode.Barrage,kartPosition)+Vector3.Up*66;
        var orbit=Rotation.From(match.KartPitch,chaseAngle+match.KartYaw,0);
        ViewCamera.FieldOfView=73+7*chaseSpeed+Max(0,chaseSpeed-1)*12;
        ViewCamera.WorldRotation=orbit;
        ViewCamera.WorldPosition=ArenaCenter+pivot-orbit.Forward*(308+22*chaseSpeed);
    }

    Rotation RideRotation(RivalMode mode,PartyPlayerState p)
    {
        float x=RacePosition(p).x;
        var direction=mode==RivalMode.Barrage?KartCircuit.Map.Forward(x,RacePosition(p).y):RivalGame.Tangent(mode,x);
        var facing=Rotation.LookAt(direction);
        if(mode==RivalMode.Gates)
            return facing*Rotation.From(-p.Speed*.059f,p.Lean*15,-p.Lean*43);
        if(mode==RivalMode.Hurdles)
            return Rotation.LookAt(p.Facing)*Rotation.FromPitch(-7);
        KartMotion.RoadScale(x,RacePosition(p).y,out _,out float grade);
        float slope=Atan(grade*Cos(p.KartAngle*PI/180))*180/PI;
        return facing*Rotation.From(-slope,p.KartAngle+Max(0,p.SpinUntil-Time.Now)*500,p.Lean*4);
    }

    void TrackView(RivalGame game)
    {
        var local=match.LocalPlayer??match.Players.FirstOrDefault();
        if(local==null)return;
        var mode=game.Mode;
        bool kart=mode==RivalMode.Barrage, flight=mode==RivalMode.Gates;
        var layer=kart?CoveMesh.Layer.Archipelago:flight?CoveMesh.Layer.Reef:CoveMesh.Layer.Track;
        Place(Asset(layer),Vector3.Zero,Color.White,Vector3.One);
        if(kart){KartCamera();Karts();return;}
        float x=local.ArenaPosition.x;
        var anchor=RivalGame.World(mode,local.ArenaPosition);
        var up=Vector3.Up;
        if(mode==RivalMode.Hurdles && match.JettyView)
        {
            JettyCamera(local,anchor);
        }
        else
        {
            var follow=RivalGame.Tangent(mode,x);
            float back=flight?313:369;
            float high=flight?125:268;
            var next=RivalGame.Road(mode,x+365,local.ArenaPosition.y);
            float tilt=flight?0:Math.Clamp((next.z-anchor.z)*.044f,-7,7);
            ViewCamera.WorldPosition=ArenaCenter+anchor-follow*back+up*(high+local.JumpHeight*.35f);
            ViewCamera.WorldRotation=Rotation.LookAt(follow)*Rotation.From((flight?12:25)-tilt,0,flight?-4*local.Lean:0);
        }
        if(flight)
        {
            foreach(var p in match.Combatants)
            {
                var at=RivalGame.World(mode,p.ArenaPosition);
                var r=RideRotation(mode,p);
                Place(Asset(CoveMesh.Layer.Glider),at,Color.White,Vector3.One).WorldRotation=r;
                foreach(int sign in new[]{-1,1})
                {
                    float len=p.BoostUntil>Time.Now?126:42;
                    Block(at+r.Left*sign*43-r.Forward*(34+len*.5f),new Vector3(len,9,9),p.ColorTint,r);
                }
            }
        }
        for(int i=1;i<=RivalGame.Obstacles;i++)
        {
            float d=i*RivalGame.Spacing;
            if(flight ? d<x-78 || d>x+3030 : Abs(d-x)>3030)continue;
            if(flight)
            {
                var at=RivalGame.Road(mode,d,RivalGame.Gate(i))+up*RivalGame.FlightHeight(i);
                Place(Asset(CoveMesh.Layer.Gate),at,Color.White,Vector3.One);
            }
            else
            {
                bool split=RivalGame.Fork(d);
                float age=match.Phase==TurnPhase.IntroCountdown?0:match.Elapsed;
                float y=i%3==0?RivalGame.Bar(i,age):0;
                float span=i%3==0?176:320;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float lo=Max(y-span,sign<0?-320:split?57:0);
                    float hi=Min(y+span,sign>0?320:split?-57:0);
                    if(hi-lo<1)continue;
                    Place(Asset(CoveMesh.Layer.Hurdle),RivalGame.Road(mode,d,(lo+hi)/2),Color.White,new Vector3(1,(hi-lo)/640,1));
                }
            }
        }
    }

    Model[] jetFrames;
    Model[] kartBodies, kartItems;
    Model kartWheel;
    void Karts()
    {
        jetFrames??=TurboClip.Load();
        kartBodies??=new[]{Model.Load("models/karts/captain.vmdl"),
            Model.Load("models/karts/pinch.vmdl"),
            Model.Load("models/karts/skipper.vmdl"),
            Model.Load("models/karts/inky.vmdl")};
        kartItems??=new[]{Model.Load("models/karts/chest.vmdl"),
            Model.Load("models/karts/turbo.vmdl"),
            Model.Load("models/karts/shield.vmdl"),
            Model.Load("models/karts/rocket.vmdl"),
            Model.Load("models/karts/oil.vmdl")};
        kartWheel??=Model.Load("models/karts/wheel.vmdl");
        const RivalMode mode=RivalMode.Barrage;
        const float scale=KartMotion.Scale;
        var up=Vector3.Up;
        foreach(var p in match.Combatants)
        {
            var position=RacePosition(p);
            var pos=RivalGame.World(mode,position);
            var rot=RideRotation(mode,p);
            Place(kartBodies[p.Character],pos,Color.White,Vector3.One*scale).WorldRotation=rot;
            if(p.Gear>0 && p!=match.LocalPlayer)
                Place(kartItems[p.Gear],pos+up*(119*scale+4*Sin(Time.Now*5)),Color.White,Vector3.One*.58f)
                    .WorldRotation=Rotation.FromYaw(Time.Now*120);
            foreach(int side in new[]{-1,1})
            {
                foreach(int axle in new[]{-1,1})
                {
                    var q=pos+rot*new Vector3(axle*35,side*36.6f,18)*scale;
                    var wheel=rot*Rotation.FromYaw(axle>0?p.Lean*19:0);
                    Place(kartWheel,q,Color.White,Vector3.One*scale).WorldRotation=wheel*Rotation.FromPitch(position.x*180/PI/(17.9f*scale));
                }
                if(p.Speed>=0 && p.BoostUntil>Time.Now)
                {
                    var nozzle=pos+rot*new Vector3(-65,side*23,24)*scale;
                    var exhaust=rot*Rotation.From(6,-side*9,0);
                    var frame=(TurboClip.Frame+(side>0?5:0))%TurboClip.Count;
                    Place(jetFrames[frame],nozzle,new Color(2,2,2),Vector3.One*scale).WorldRotation=exhaust;
                }
            }
            if(p.ShieldUntil>Time.Now)
                for(int j=0;j<9;j++)Disc(pos+up*(30*scale)+Rotation.FromYaw(j*40+Time.Now*176)*Vector3.Forward*(81*scale),14,new Color(.24f,1,2),14);
        }
        for(int i=0;i<match.Pickups.Count;i++)
        {
            if(match.Pickups[i]>Time.Now)continue;
            var at=RivalGame.World(mode,RivalGame.Box(i))+up*(49+7*Sin(Time.Now*4+i));
            var r=Rotation.From(14,Time.Now*74+i*45,15);
            Place(kartItems[0],at,Color.White,Vector3.One*.8f).WorldRotation=r;
        }
        foreach(var shot in match.Shots)
        {
            var at=shot.At(Time.Now);
            var pos=RivalGame.World(mode,at);
            if(shot.Velocity.Length<1) Disc(pos+up*4,114,Color.Black,7);
            else
            {
                var dir=KartCircuit.Map.Forward(at.x,at.y);
                Place(kartItems[3],pos+up*35,Color.White,Vector3.One).WorldRotation=Rotation.LookAt(dir);
                Disc(pos+up*35-dir*40,24,new Color(2,1,.1f),24);
            }
        }
    }
}
