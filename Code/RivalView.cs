using System;

public sealed partial class BoardView
{
    readonly List<ModelRenderer> rivalProps=new();
    int rivalUsed;
    ModelRenderer Place(Model model,Vector3 position,Color color,Vector3 scale)
    {
        if(rivalUsed==rivalProps.Count) rivalProps.Add(Prop("Minigame prop",model));
        var mesh=rivalProps[rivalUsed++];
        if(mesh.Model!=model) mesh.Model=model;
        mesh.Enabled=true;
        mesh.WorldPosition=ArenaCenter+position;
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
        if(match.InArena && !OnPodium && match.Challenge.GameMode is RivalGame game)
        {
            if(game.Race) TrackView(game);
            else DuelView(game);
            foreach(var p in match.Combatants)
                Disc(p.ArenaPosition+Vector3.Up*4,68,p.ColorTint);
            foreach(var shot in match.Shots)
            {
                var at=shot.At(Time.Now);
                if(game.Mode==RivalMode.Mines)
                {
                    Place(mineModel,at+Vector3.Up*22,Color.White,Vector3.One*43/mineModel.Bounds.Size.z);
                    float pulse=1+.09f*MathF.Sin(19*Time.Now);
                    Place(Asset(CoveMesh.Layer.Warning),at,Color.White*pulse,Vector3.One*148/CoinRain.BlastRadius);
                    Disc(at+Vector3.Up*4,296*Math.Clamp((Time.Now-shot.Born)/1.6f,0,1),new Color(1,.17f,.08f));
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
                var tint=seat<0 ? new Color(.94f,.87f,.73f):match.Seats[seat].ColorTint;
                Place(board.Deck,RivalGame.Cell(i)+up,tint,new Vector3(92,92,5)/board.Deck.Bounds.Size);
            }
        }
        if(mode is RivalMode.Hill or RivalMode.Pearl)
        {
            var point=mode==RivalMode.Hill?match.Objective:RivalGame.Vault;
            float size=mode==RivalMode.Hill?230:180;
            Disc(point+up*2,size,gold);
            Disc(point+up*3,size-22,new Color(.08f,.32f,.5f));
            for(int i=0;i<8;i++)
                Disc(point+up*6+Rotation.FromYaw(Time.Now*53+i*45)*Vector3.Forward*(size*.46f),13,Color.White,10);
        }
        if(mode is not (RivalMode.Crown or RivalMode.Fuse or RivalMode.Pearl)) return;
        var owner=match.Combatants.FirstOrDefault(p=>p.Seat==match.Carrier);
        var at=(owner==null?match.Objective+up*48:owner.ArenaPosition+up*(110+owner.JumpHeight))+up*MathF.Sin(Time.Now*5)*6;
        if(mode==RivalMode.Pearl)
        {
            Disc(at,43,new Color(.63f,1,1),43);
            Disc(at+new Vector3(-11,7,14),11,Color.White,11);
        }
        else if(mode==RivalMode.Crown)
        {
            Place(Asset(CoveMesh.Layer.Crown),at,Color.White,Vector3.One).WorldRotation=Rotation.FromYaw(Time.Now*110);
        }
        else
        {
            float pulse=1+.16f*MathF.Sin(Time.Now*(match.Detonate-Time.Now<2?21:8));
            Place(mineModel,at,new Color(2,.3f,.16f),Vector3.One*52*pulse/mineModel.Bounds.Size.z);
        }
    }

    void TrackView(RivalGame game)
    {
        var local=match.LocalPlayer??match.Players.FirstOrDefault();
        if(local==null) return;
        var focusPoint=local.ArenaPosition;
        RaceCamera(game,local);
        for(int i=1;i<=RivalGame.Obstacles;i++)
        {
            var row=Vector3.Forward*i*RivalGame.Spacing;
            if(row.x<focusPoint.x-225 || row.x>focusPoint.x+3300) continue;
            if(game.Mode==RivalMode.Gates)
                Place(Asset(CoveMesh.Layer.Gate),row.WithY(RivalGame.Gate(i)),Color.White,Vector3.One);
            else if(game.Mode==RivalMode.Hurdles)
            {
                bool sliding=i%3==0;
                float age=match.Phase==TurnPhase.IntroCountdown?0:match.Elapsed;
                Place(Asset(CoveMesh.Layer.Hurdle),row.WithY(sliding?RivalGame.Bar(i,age):0),Color.White,new Vector3(1,sliding?.55f:1,1));
            }
            else for(int j=0;j<2;j++)
            {
                var at=row.WithY(RivalGame.Buoy(i,j));
                Place(mineModel,at+Vector3.Up*25,Color.White,Vector3.One*52/mineModel.Bounds.Size.z);
                Disc(at+Vector3.Up*3,108,new Color(1,.16f,.08f));
            }
        }
    }
}
