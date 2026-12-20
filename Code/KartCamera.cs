using System;

public sealed partial class BoardGameManager
{
    internal float KartYaw {get;private set;}
    internal float KartPitch {get;private set;}=14;
    internal bool KartLook => !MenuOpen && Phase is (TurnPhase.IntroCountdown or TurnPhase.ActiveMatch)
        && LocalPlayer!=null && Challenge?.GameMode is RivalGame { Mode:RivalMode.Barrage };
    bool kartOrbit, capturedKartMouse;
    float orbitUntil;

    void UpdateKartLook()
    {
        bool active=Phase is (TurnPhase.IntroCountdown or TurnPhase.ActiveMatch or TurnPhase.MatchEnded)
            && Challenge?.GameMode is RivalGame { Mode:RivalMode.Barrage } && LocalPlayer!=null;
        if(active && (!kartOrbit || (KartLook && Input.Keyboard.Pressed("r"))))
        {
            orbitUntil=0;
            KartYaw=0;
            KartPitch=14;
        }
        else if(KartLook && capturedKartMouse)
        {
            var look=Input.AnalogLook;
            if(MathF.Abs(look.yaw)+MathF.Abs(look.pitch)>.02f) orbitUntil=Time.Now+1.25f;
            KartYaw=MathF.IEEERemainder(KartYaw+look.yaw,360);
            KartPitch=Math.Clamp(KartPitch+look.pitch,5,72);
        }
        if(active && Time.Now>orbitUntil)
        {
            float decay=MathF.Exp(-5*Time.Delta);
            KartYaw*=decay;
            KartPitch=14+(KartPitch-14)*decay;
        }
        capturedKartMouse=KartLook;
        kartOrbit=active;
    }
}
