using System;

public sealed partial class BoardView
{
    readonly Dictionary<CoveItem,Model> arsenal = new();
    bool Striking => match.Phase == TurnPhase.Strike && match.CurrentPlayer != null;
    float HitAge => match.Elapsed - match.ContactTime;
    Vector3 StrikeFeet(PartyPlayerState player)
    {
        // Adjacent seats share very little room on one disc. Separate the two fighters for the hit.
        if (!match.Hazard && match.CurrentPlayer.CurrentTileIndex==match.StrikeTile)
            return match.Tiles[match.StrikeTile].WorldPosition + Vector3.Up*4
                + Vector3.Right*(player.IsTurnActive ? -35 : 35);
        return Spot(player,player.IsTurnActive && !match.Hazard ? player.CurrentTileIndex : match.StrikeTile);
    }

    Vector3 StrikeTarget => match.VictimSeat<0 ? match.MissPoint : StrikeFeet(match.Seats[match.VictimSeat]) + Vector3.Up*38;
    Vector3 StrikeSource
    {
        get
        {
            if (!match.Hazard) return StrikeFeet(match.CurrentPlayer)+Vector3.Up*38;
            // Map the crater and the two gun ports from CoveLandmarks to board axes.
            float scale = BoardBuilder.MapScale;
            if (match.Eruption) return new Vector3(165*scale,-935*scale,316);
            return match.StrikeTile==42 ? new Vector3(-128*scale,-88*scale,-29)
                : new Vector3(21*scale,134*scale,-29);
        }
    }

    void FrameStrike(ref Vector3 target,ref float zoom)
    {
        var end = StrikeTarget;
        var start = StrikeSource;
        float follow = Smooth((match.Elapsed-.34f)/(match.ContactTime-.34f));
        target = Vector3.Lerp((start+end)*.5f,end,follow);
        float wide = MathF.Max(460,(end-start).Length*1.14f+225);
        zoom = wide+(425-wide)*follow;
    }

    void StrikePose(PartyPlayerState p,SkinnedModelRenderer pawn,Vector3 feet)
    {
        var aim = (StrikeTarget-StrikeSource).WithZ(0).Normal;
        if (p.Seat!=match.VictimSeat)
        {
            if (p.IsTurnActive) pawn.WorldRotation=Rotation.LookAt(aim);
            return;
        }
        float t = HitAge;
        float down = Smooth(t/.29f)*(1-Smooth((t-.68f)/.54f));
        float bounce = MathF.Sin(Math.Clamp(t/.36f,0,1)*MathF.PI);
        var facing = Rotation.Slerp(Rotation.LookAt(-aim),Rotation.From(-26,180,0),Smooth((t-.85f)/.48f));
        pawn.WorldRotation = facing*Rotation.FromPitch(-78*down);
        pawn.WorldPosition = feet + Vector3.Up*(1-pawn.Model.Bounds.Mins.z*pawn.WorldScale.z+19*down+18*bounce)
            + aim*(13*bounce-12*down);
    }

    void StrikeEffects()
    {
        var a=StrikeSource;
        var b=StrikeTarget;
        var dir=(b-a).Normal;
        var fire=new Color(3,.46f,.025f);
        var gold=new Color(3,1.9f,.16f);
        var smoke=new Color(.32f,.27f,.32f);
        float age=HitAge;
        void Orb(Vector3 at,float size,Color color)
        {
            if(size>.05f) PlaceWorld(board.Pad,at,color,Vector3.One*size/board.Pad.Bounds.Size);
        }
        if(match.Hazard)
        {
            float t=(match.Elapsed-.28f)/1.1f;
            bool lava=match.Eruption;
            for(int i=0;i<23;i++)
            {
                float u=t-(i%6)*.035f;
                if(u<0 || u>1) continue;
                var radial=Rotation.FromYaw(i*137.5f).Forward;
                var pos=a+radial*u*(56+i%5*21)+Vector3.Up*u*(lava?320+i%4*59:165);
                if(!lava) pos+=dir*74*u;
                Orb(pos,(1-u)*(lava?58:44),i%3==0 || !lava && u>.2f ? smoke : i%2==0?gold:fire);
            }
            for(int i=0;i<(lava?7:1);i++)
            {
                for(int j=0;j<7;j++)
                {
                    float u=(t-i*.042f-j*.019f)/(1-i*.042f);
                    if(u<0 || u>1) continue;
                    float arc=4*u*(1-u);
                    var path=Vector3.Lerp(a,b,u)+Vector3.Up*(lava?175+i*24:146)*arc;
                    path+=Rotation.FromYaw(i*137.5f).Forward*i*18*arc;
                    Orb(path,(i==0?49:25)*(1-j*.13f),j==0 && !lava ? new Color(.033f,.021f,.06f) : j%2==0?fire:gold);
                }
            }
        }
        else if(match.Weapon==CoveItem.Cannonball)
        {
            float u=Math.Clamp(1+age/.18f,0,1);
            if(age<0) Orb(Vector3.Lerp(a,b,u)+Vector3.Up*(220*u*(1-u)),23,Color.Black);
        }
        else
        {
            var weapon=match.Weapon;
            bool glove=weapon==CoveItem.BoxingGlove;
            if(!arsenal.TryGetValue(weapon,out var model))
                arsenal[weapon]=model=Model.Load($"models/arsenal/{weapon.ToString().ToLowerInvariant()}.vmdl");
            float show=Smooth(match.Elapsed/.18f)*(1-Smooth((age-.16f)/.24f));
            var rotation=Rotation.LookAt(dir);
            float length=MathF.Min(70,(b-a).Length*.67f);
            var grip=a+dir*(length*.42f)+rotation.Right*11;
            if(glove) grip=Vector3.Lerp(grip,b, Smooth((age+.19f)/.19f)*(1-Smooth(age/.23f)));
            float recoil=MathF.Sin(Math.Clamp((age+.18f)/.2f,0,1)*MathF.PI);
            if(show>0)
            {
                var prop=PlaceWorld(model,grip-dir*recoil*8,Color.White,Vector3.One*show*(glove?37/model.Bounds.Size.z:length/model.Bounds.Size.y));
                prop.WorldRotation=rotation*(glove?Rotation.FromPitch(68):Rotation.FromPitch(-9*recoil)*Rotation.FromYaw(-90));
            }
            if(!glove && age>=-.18f && age<=0)
            {
                var muzzle=a+dir*length+rotation.Right*11;
                float t=1+age/.18f;
                Orb(muzzle,35*(1-t),gold);
                for(int i=0;i<(weapon==CoveItem.Sniper?1:7);i++)
                {
                    var offset=rotation*Rotation.FromRoll(60*i).Up*(i==0?0:12);
                    for(int j=0;j<5;j++)
                        Orb(Vector3.Lerp(muzzle,b+offset,MathF.Max(0,t-j*.045f)),(5-j*.73f),gold);
                }
            }
        }
        if(age<0 || age>.65f) return;
        bool blood=match.VictimSeat>=0 && match.Weapon is (CoveItem.Sniper or CoveItem.Shotgun);
        Orb(b,41*(1-Smooth(age/.14f)),gold);
        for(int i=0;i<24;i++)
        {
            float t=age/.65f;
            var v=Rotation.FromYaw(i*137.5f).Forward*(55+i%5*18)+dir.WithZ(0)*48;
            var drop=b+v*t+Vector3.Up*(t*(94+i%5*22)-230*t*t);
            var tint=blood ? (i%2==0 ? new Color(.59f,.002f,.025f) : new Color(1.45f,.008f,.013f))
                : i%2==0 ? gold : fire;
            if(drop.z>b.z-34) Orb(drop,(1-t)*(9+i%4*3),tint);
        }
    }
}
