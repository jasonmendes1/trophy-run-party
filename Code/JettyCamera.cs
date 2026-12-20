using System;

public sealed partial class BoardGameManager
{
    internal bool JettyView => Phase is TurnPhase.IntroCountdown or TurnPhase.ActiveMatch or TurnPhase.MatchEnded
        && Challenge?.GameMode is RivalGame { Mode:RivalMode.Hurdles } && LocalPlayer!=null;
    internal bool JettyLook => JettyView && !MenuOpen && Phase!=TurnPhase.MatchEnded;
    internal float JettyYaw {get;private set;}
    internal float JettyPitch {get;private set;}=18;
    bool hadJettyView,hadMouse;

    void UpdateJettyLook()
    {
        bool active=JettyView;
        if(active && !hadJettyView)
        {
            // Face down the starting straight once. Bends never steer the camera.
            var forward=RivalGame.Tangent(RivalMode.Hurdles,0);
            JettyYaw=MathF.Atan2(forward.y,forward.x)*180/MathF.PI;
            JettyPitch=18;
        }
        if(JettyLook && hadMouse)
        {
            var look=Input.AnalogLook;
            JettyYaw=(JettyYaw+look.yaw)%360;
            JettyPitch=Math.Clamp(JettyPitch+look.pitch,-12,68);
        }
        hadMouse=JettyLook;
        hadJettyView=active;
    }
}

public sealed partial class BoardView
{
    const float JettyDistance=330;
    float jettyBoom=JettyDistance;

    void JettyCamera(PartyPlayerState local,Vector3 anchor)
    {
        var orbit=Rotation.From(match.JettyPitch,match.JettyYaw,0);
        var pivot=anchor+Vector3.Up*(68+local.JumpHeight);
        // The procedural pier has no physics collider. Shorten the boom on hills
        // and near the high fork so free-look cannot put the camera under the deck.
        float clear=JettyDistance;
        for(float d=32;d<=JettyDistance;d+=8)
        {
            var sample=pivot-orbit.Forward*d;
            if(sample.x< -600 || sample.x>10280 || RivalGame.Gap(sample.x))continue;
            float lane=sample.y-RivalGame.Road(RivalMode.Hurdles,sample.x,0).y;
            if(MathF.Abs(lane)>352 || (RivalGame.Fork(sample.x) && MathF.Abs(lane)<52))continue;
            float deck=RivalGame.Road(RivalMode.Hurdles,sample.x,lane).z;
            if(sample.z>deck+22)continue;
            clear=d-12;
            break;
        }
        jettyBoom=Math.Min(clear,jettyBoom+Time.Delta*550);
        ViewCamera.WorldRotation=orbit;
        ViewCamera.WorldPosition=ArenaCenter+pivot-orbit.Forward*jettyBoom;
    }
}
