using System;

public sealed partial class BoardView
{
    readonly List<ModelRenderer> rivalProps=new();
    int rivalUsed;
    ModelRenderer Place(Model model,Vector3 position,Color color,Vector3 scale)
    {
        return PlaceWorld(model,ArenaCenter+position,color,scale);
    }

    ModelRenderer PlaceWorld(Model model,Vector3 position,Color color,Vector3 scale)
    {
        if(rivalUsed==rivalProps.Count) rivalProps.Add(Prop("Minigame prop",model));
        var mesh=rivalProps[rivalUsed++];
        if(mesh.Model!=model) mesh.Model=model;
        mesh.Enabled=true;
        mesh.WorldPosition=position;
        mesh.WorldRotation=Rotation.Identity;
        mesh.WorldScale=scale;
        mesh.Tint=color;
        return mesh;
    }
    void Disc(Vector3 center,float diameter,Color color,float height=4)
        => Place(board.Pad,center,color,new Vector3(diameter,diameter,height)/board.Pad.Bounds.Size);

    void RivalScene()
    {
        rivalUsed=0;
        if(!match.SnowView) ResetSnowView();
        if(match.Aiming) DrawAim();
        DrawCupGuide();
        DrawCupChest();
        if(!match.ChallengeVisible && !match.Ceremony && match.Phase!=TurnPhase.WaitingForPlayers) ShowDroppedCoins();
        if(Striking) StrikeEffects();
        if(!match.InArena || match.Challenge.GameMode is not RivalGame { Mode:RivalMode.Ink }) Array.Clear(inkOwners);
        if(match.InArena && !OnPodium && match.Challenge.GameMode is PowderPier) DrawPier();
        if(match.InArena && !OnPodium && match.Challenge.GameMode is RivalGame game)
        {
            if(game.Mode==RivalMode.Snowball) SnowViewFrame();
            else if(game.Race) TrackView(game);
            else DuelView(game);
            if(!game.Race && game.Mode!=RivalMode.Snowball) foreach(var shot in match.Shots)
            {
                var at=shot.At(Time.Now);
                if(game.Mode==RivalMode.Mines)
                {
                    at+=Vector3.Up*12;
                    float toss=Math.Clamp((Time.Now-shot.Born)/.22f,0,1);
                    var hand=match.Seats[shot.Owner].ArenaPosition+Vector3.Up*48;
                    var mine=Vector3.Lerp(hand,at+Vector3.Up*22,toss)+Vector3.Up*(220*toss*(1-toss));
                    Place(mineModel,mine,Color.White,Vector3.One*43/mineModel.Bounds.Size.z);
                    float pulse=1+.09f*MathF.Sin(19*Time.Now);
                    Place(Asset(CoveMesh.Layer.Warning),at,Color.White*pulse,Vector3.One*RivalGame.MineRadius/CoinRain.BlastRadius);
                    Disc(at+Vector3.Up*4,2*RivalGame.MineRadius*Math.Clamp((Time.Now-shot.Born)/RivalGame.MineFuse,0,1),new Color(1,.17f,.08f));
                }
                else
                {
                    var color=match.Seats[shot.Owner].ColorTint;
                    for(int i=0;i<4;i++)
                        Disc(at+Vector3.Up*37-shot.Velocity.Normal*i*17,32-i*7,i==0?Color.Black:color,32-i*7);
                }
            }
        }
        for(int i=rivalUsed;i<rivalProps.Count;i++) rivalProps[i].Enabled=false;
    }

    void DuelView(RivalGame game)
    {
        ThemedArena(game);
        var mode=game.Mode;
        var up=Vector3.Up;
        var gold=new Color(1,.7f,.06f);
        if(mode==RivalMode.Ink)
        {
            for(int i=0;i<match.Ink.Count;i++)
            {
                var seat=match.Ink[i];
                var tint=seat<0 ? BlankInkTile:InkPaint(match.Seats[seat]);
                PaintTile(i,seat,tint);
            }
            foreach(var p in match.Combatants)
            {
                var feet=p.ArenaPosition+up*8;
                Disc(feet,86,new Color(.012f,.005f,.023f),2);
                Disc(feet+up*2,72,InkPaint(p),2);
            }
        }
        if(mode==RivalMode.Pearl) FishingView();
        if(mode==RivalMode.Hill)
        {
            var point=match.Objective;
            float size=230;
            Disc(point+up*2,size,gold);
            Disc(point+up*3,size-22,new Color(.08f,.32f,.5f));
            for(int i=0;i<8;i++)
                Disc(point+up*6+Rotation.FromYaw(Time.Now*53+i*45)*Vector3.Forward*(size*.46f),13,Color.White,10);
        }
        if(mode==RivalMode.Mines) ShowRecords();
        if(mode==RivalMode.Crown) ShowPunches();
        if(mode is not (RivalMode.Crown or RivalMode.Fuse)) return;
        var owner=match.Combatants.FirstOrDefault(p=>p.Seat==match.Carrier);
        if(mode==RivalMode.Fuse)
        {
            RelayBlood();
            if(match.RelayWinner<0 && (match.RelayDeadline==0 || owner!=null || match.HuntedSeat>=0 || match.ThrownAt>0)) ShowLarva(owner);
            return;
        }
        var at=(owner==null?match.Objective+up*48:owner.ArenaPosition+up*(110+owner.JumpHeight))+up*MathF.Sin(Time.Now*5)*6;
        Place(Asset(CoveMesh.Layer.Crown),at,Color.White,Vector3.One).WorldRotation=Rotation.FromYaw(Time.Now*110);
    }

    // Deeper versions of the lobby swatches keep sunlit tiles distinct from blank paper.
    static readonly Color BlankInkTile=new(.54f,.48f,.39f);
    static readonly Color[] InkSwatches={
        new(.75f,.018f,.012f),new(.003f,.18f,.76f),new(.75f,.42f,.003f),new(.002f,.52f,.055f),
        new(.22f,.012f,.62f),new(.74f,.008f,.22f),new(.12f,.15f,.19f),new(.8f,.105f,.003f)
    };
    static Color InkPaint(PartyPlayerState player)
    {
        int index=Array.IndexOf(BoardGameManager.Palette,player.ColorTint);
        return index>=0 ? InkSwatches[index] : player.ColorTint;
    }
    readonly int[] inkOwners=new int[RivalGame.InkCount];
    readonly float[] inkAt=new float[RivalGame.InkCount];
    void PaintTile(int i,int seat,Color color)
    {
        if(inkOwners[i]!=seat+1){inkAt[i]=Time.Now;inkOwners[i]=seat+1;}
        var pos=RivalGame.Cell(i)+Vector3.Up;
        float t=seat<0?1:Math.Clamp((Time.Now-inkAt[i])/.38f,0,1);
        if(t<1)
        {
            Block(pos,new Vector3(92,92,4),BlankInkTile,Rotation.Identity);
            float splash=MathF.Sin(t*MathF.PI);
            for(int j=0;j<7;j++)
            {
                var off=Rotation.FromYaw(51*j+23*i)*Vector3.Forward*(20+t*49);
                Disc(pos+off+Vector3.Up*(7+splash*(28+j*4)),10*splash+1,color,14*splash+1);
            }
        }
        float width=1+91*(1-(1-t)*(1-t)*(1-t));
        Block(pos+Vector3.Up*2,new Vector3(width,width,5),color,Rotation.Identity);
    }

    void FishingView()
    {
        Block(new Vector3(205,0,1),new Vector3(93,1260,8),new Color(.59f,.29f,.14f),Rotation.Identity);
        for(int i=0;i<match.Pickups.Count;i++)
        {
            if(match.Pickups[i]>Time.Now) continue;
            var at=RivalGame.Treasure(i,match.Phase==TurnPhase.IntroCountdown?0:match.Elapsed);
            Shell(at+Vector3.Up*23,RivalGame.Value(i));
        }
        foreach(var p in match.Combatants)
        {
            if(p.StunnedUntil>Time.Now){PearlBlast(p);continue;}
            var tip=RivalGame.HookTip(p)+Vector3.Up*23;
            Block(tip+Vector3.Forward*((p.Hook+45)*.5f),new Vector3(45+p.Hook,5,6),p.ColorTint,Rotation.Identity);
            Disc(tip,20,p.ColorTint,20);
            if(p.Cargo!=0) Shell(tip-Vector3.Forward*18,p.Cargo);
        }
    }
    void Shell(Vector3 at,int value)
    {
        if(value<0) {Place(mineModel,at,new Color(2,.12f,.1f),Vector3.One*47/mineModel.Bounds.Size.z);return;}
        float size=26+5*value;
        Disc(at,size,value==4?new Color(1,.73f,.12f):new Color(.62f,1,1),size);
        Disc(at+new Vector3(-8,5,size*.41f),10,Color.White,10);
    }
}
