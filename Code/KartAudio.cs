using System;

public sealed partial class BoardView
{
    SoundHandle motor, tyres, rushingAir;
    int startingLight, transmission;
    float revs=.75f;
    int lastGear, reelTick;
    bool finalLap;

    static SoundHandle KartSound(string name,float volume,float pitch=1)
    {
        var file=SoundFile.Load($"sounds/cove/kart_{name}.wav");
        if(file==null)return null;
        var sound=Sound.PlayFile(file);
        if(!sound.IsValid())return null;
        sound.TargetMixer=CoveAudio.Effects.Target;
        sound.ListenLocal=true;
        sound.SpacialBlend=0;
        sound.DistanceAttenuation=false;
        sound.OcclusionEnabled=false;
        sound.Volume=volume;
        sound.Pitch=pitch;
        return sound;
    }

    static void FadeKartSound(ref SoundHandle handle)
    {
        if(handle.IsValid())handle.Stop(.09f);
        handle=null;
    }

    protected override void OnDisabled()
    {
        StopKartAudio();
        ResetKartCamera();
    }

    void StopKartAudio()
    {
        FadeKartSound(ref motor);
        FadeKartSound(ref tyres);
        FadeKartSound(ref rushingAir);
        startingLight=transmission=0;
        revs=.75f;
        lastGear=reelTick=0;
        finalLap=false;
    }

    void UpdateKartAudio()
    {
        if(Application.IsDedicatedServer)return;
        if(match.Phase is not (TurnPhase.IntroCountdown or TurnPhase.ActiveMatch)
            || match.Challenge?.GameMode is not RivalGame { Mode:RivalMode.Barrage }
            || match.LocalPlayer is not {} p)
        {
            if(motor!=null || tyres!=null || rushingAir!=null || startingLight!=0 || finalLap || lastGear!=0) StopKartAudio();
            return;
        }

        float speed=Math.Clamp(MathF.Abs(p.Speed)/KartMotion.Cruise,0,1.4f);
        bool staging=match.Phase==TurnPhase.IntroCountdown;
        int light=staging?Math.Max(1,PartyMatchController.Countdown-(int)match.Elapsed):0;
        if(light!=startingLight)KartSound(staging?"lights":"launch",.82f);
        startingLight=light;

        int gear=p.Speed<0?0:speed>.80f?2:speed>.42f?1:0;
        if(gear>transmission)KartSound("shift",.6f);
        if(gear>=transmission || speed<(transmission==2?.74f:.36f))transmission=gear;
        float target=.75f+speed*1.35f-transmission*.18f;
        if(staging)target+=.25f*MathF.Pow(MathF.Sin(match.Elapsed*MathF.PI),4);
        if(speed>.32f)
        {
            if(!rushingAir.IsValid() || !rushingAir.IsPlaying)rushingAir=KartSound("air",0);
            if(rushingAir.IsValid())
            {
                rushingAir.Volume=(speed-.32f)*.27f;
                rushingAir.Pitch=.6f+speed*.55f;
            }
        }
        else if(rushingAir!=null)FadeKartSound(ref rushingAir);
        revs+=(target-revs)*Math.Min(1,Time.Delta*11);
        if(!motor.IsValid() || !motor.IsPlaying)motor=KartSound("motor",.2f,revs);
        if(motor.IsValid())
        {
            motor.Pitch=revs;
            motor.Volume=.14f+.10f*speed;
        }
        if(p.Drifting || p.SpinUntil>Time.Now)
        {
            if(!tyres.IsValid() || !tyres.IsPlaying)tyres=KartSound("tyres",.34f);
            if(tyres.IsValid())tyres.Pitch=.86f+.28f*speed;
        }
        else if(tyres!=null)FadeKartSound(ref tyres);

        if(p.Gear<0)
        {
            int frame=(int)RivalGame.Reel(p.ItemReadyAt);
            if(lastGear>=0)KartSound("box",.74f);
            else if(frame!=reelTick)KartSound("tick",.42f,.9f+frame*.035f);
            reelTick=frame;
        }
        else if(p.Gear>0 && lastGear<=0)KartSound("ready",.78f);
        lastGear=p.Gear;
        if(!finalLap && p.Points>=RivalGame.KartFinish-RivalGame.Lap)
        {
            finalLap=true;
            KartSound("lap",.8f);
        }
    }
}
