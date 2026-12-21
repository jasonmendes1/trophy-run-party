using System;

public sealed partial class RivalGame
{
    public const float MineRadius=142, MineFuse=.86f, RecordRadius=152;
    public static Vector3 RecordAt(float elapsed) => new(0, (((int)(elapsed/7)%4) switch
    {
        1=>422, 3=>-422, _=>0
    }),0);

    public static Vector3 MineAim(PartyPlayerState p)
    {
        var aim=p.ArenaPosition+p.Facing*172;
        return new(Math.Clamp(aim.x,-LimitX,LimitX),Math.Clamp(aim.y,-LimitY,LimitY),0);
    }

    public void Punch(PartyPlayerState p)
    {
        if(Mode!=RivalMode.Crown || p.StunnedUntil>Time.Now || p.PunchReady>Time.Now) return;
        p.ActedAt=Time.Now;
        p.PunchReady=Time.Now+2.35f;
        p.ShoveHits=0;
        match.PlayCue("swing");
    }

    void ResolvePunches()
    {
        foreach(var p in fighters)
        {
            if(p.ActedAt<=0 || p.ShoveHits!=0 || Time.Now-p.ActedAt is <.115f or >.32f) continue;
            PartyPlayerState victim=null;
            float closest=95;
            foreach(var q in fighters)
            {
                if(q==p || q.StunnedUntil>Time.Now) continue;
                var delta=q.ArenaPosition-p.ArenaPosition;
                if(MathF.Abs(delta.z+q.JumpHeight-p.JumpHeight)>48) continue;
                var flat=delta.WithZ(0);
                if(flat.Length>closest || Vector3.Dot(flat,p.Facing)<flat.Length*.42f) continue;
                closest=flat.Length;
                victim=q;
            }
            if(victim==null) continue;
            p.ShoveHits=1;
            victim.LeapUntil=0;
            victim.Impulse=p.Facing*245;
            Stun(victim,1.5f);
            match.PlayCue("punch");
        }
    }
}

public sealed partial class BoardView
{
    void ShowPunches()
    {
        foreach(var p in match.Combatants)
        {
            var chest=p.ArenaPosition+Vector3.Up*(p.JumpHeight+38);
            if(p.StunnedUntil>Time.Now)
            {
                for(int i=0;i<3;i++)
                    Disc(chest+Vector3.Up*39+Rotation.FromYaw(Time.Now*260+i*120).Forward*23,10,new Color(2,1.6f,.06f),9);
            }
            float age=Time.Now-p.ActedAt;
            if(p.ActedAt<=0 || age<0 || age>.4f) continue;
            if(!arsenal.TryGetValue(CoveItem.BoxingGlove,out var glove))
                arsenal[CoveItem.BoxingGlove]=glove=Model.Load("models/arsenal/boxingglove.vmdl");
            float thrust=MathF.Sin(age*MathF.PI/.4f);
            var rotation=Rotation.LookAt(p.Facing);
            var fist=chest+p.Facing*(14+58*thrust)+rotation.Right*11;
            Place(glove,fist,Color.White,Vector3.One*36/glove.Bounds.Size.z*Math.Min(1,thrust*4))
                .WorldRotation=rotation*Rotation.FromPitch(68);
        }
    }

    void ShowRecords()
    {
        var center=match.Objective+Vector3.Up*6;
        const float width=RivalGame.RecordRadius*2;
        Disc(center,width,new Color(2,1.4f,.1f));
        Disc(center+Vector3.Up*2,width-20,new Color(.18f,.08f,.23f));
        for(int i=0;i<12;i++)
            Disc(center+Vector3.Up*6+Rotation.FromYaw(i*30+Time.Now*68).Forward*130,12,new Color(2,1.3f,.04f),6);
        if(match.LocalPlayer is {} me && me.StunnedUntil<=Time.Now)
            Disc(RivalGame.MineAim(me)+Vector3.Up*13,22,new Color(.12f,2,2));
    }
}
