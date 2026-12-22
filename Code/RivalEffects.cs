using System;

internal sealed partial class CoveMesh
{
    void CrownModel()
    {
        Cone(-Z*13,23,26,17,Gold,20);
        Cone(-Z*11,25,26,4,0xffed85,20);
        for(int i=0;i<8;i++)
        {
            var d=Rad(i*MathF.Tau/8);
            var p=d*22+Z*3;
            Cone(p,10,2,18,Gold,6);
            Cone(p+Z*18,4,2,5,0xfff0a3,6);
            Cone(d*25-Z*6,5,5,8,i%2==0?0xff285e:0x24cdff,6);
        }
    }
}

public sealed partial class BoardView
{
    readonly Dictionary<RivalMode,Model> stages=new();

    void ThemedArena(RivalGame game)
    {
        if(!stages.TryGetValue(game.Mode,out var model))
        {
            model=new CoveMesh().Build(Material.Load("materials/default/vertex_color.vmat"),CoveMesh.Layer.Rival,game.Mode);
            stages.Add(game.Mode,model);
        }
        Place(model,Vector3.Zero,Color.White,Vector3.One);
        float pitch=game.Mode switch {
            RivalMode.Crown=>74, RivalMode.Ink=>86, RivalMode.Fuse=>72,
            RivalMode.Mines=>71, RivalMode.Hill=>56, RivalMode.Pearl=>59, _=>65
        };
        if(game.Mode==RivalMode.Broadside) pitch=62;
        ViewCamera.WorldRotation=Rotation.FromPitch(pitch);
        // Bias toward the near shore so the closest spawn stays visible at the tighter zoom.
        var focus=game.Mode==RivalMode.Crown ? ArenaCenter-Vector3.Forward*55 : ArenaCenter+Vector3.Up*47;
        float range=game.Mode switch
        {
            // Horizontal FOV crops the top and bottom on ultrawide displays.
            RivalMode.Crown=>1420*Math.Max(1f,Screen.Aspect/(16f/9f)),
            RivalMode.Ink=>1480,
            RivalMode.Fuse or RivalMode.Broadside=>1570,
            _=>pitch<60?1360:1220
        };
        ViewCamera.WorldPosition=focus-ViewCamera.WorldRotation.Forward*range;
        float t=Time.Now;
        switch(game.Mode)
        {
            case RivalMode.Fuse:
                float left=match.RelayDeadline>0 ? Math.Clamp(match.RelayDeadline-t,0,RivalGame.LarvaLifetime):RivalGame.LarvaLifetime;
                var dir=Rotation.FromYaw(left*360/RivalGame.LarvaLifetime)*Vector3.Forward;
                var hand=Place(board.Deck,dir*90+Vector3.Up*132,left<2?new Color(2,.07f,.02f):new Color(1,.82f,.24f),
                    new Vector3(180,9,3)/board.Deck.Bounds.Size);
                hand.WorldRotation=Rotation.LookAt(dir);
                Disc(Vector3.Up*135,33,Color.White);
                for(int i=0;i<10;i++)
                    Disc(new Vector3(222,162-36*i,6),21,left*10/RivalGame.LarvaLifetime>i?new Color(2,.37f,.12f):Color.Black);
                break;
            case RivalMode.Mines:
                for(int i=0;i<33;i++)
                {
                    float wave=.5f+.5f*MathF.Sin(i*.8f+t*5)*MathF.Cos(i+.8f*t);
                    float h=22+wave*118;
                    var tint=i%2==0?new Color(1,.15f,.63f):new Color(.14f,1,1);
                    Place(board.Deck,new Vector3(292,(i-16)*38,h*.5f-28),tint,new Vector3(26,29,h)/board.Deck.Bounds.Size);
                }
                for(int j=-1;j<=1;j++)
                {
                    var needle=Rotation.FromYaw(t*147+j*84)*Vector3.Forward;
                    Disc(new Vector3(0,j*422,5)+needle*42,13,Color.White);
                }
                break;
            case RivalMode.Pearl:
                for(int i=0;i<22;i++)
                {
                    float u=(t*.32f+i*.623f)%1;
                    var p=new Vector3(i%2==0?286:-288,536*MathF.Sin(i*2.7f)+11*MathF.Cos(t+i),137*u);
                    float size=5+i%5*2;
                    Disc(p,size,new Color(.56f,1,1),size);
                }
                break;
            case RivalMode.Hill:
                for(int i=0;i<9;i++)
                {
                    var d=Rotation.FromYaw(i*40+t*14)*Vector3.Forward;
                    Disc(match.Objective+d*118+Vector3.Up*4,32,new Color(1,.43f,.63f),8);
                }
                break;
            case RivalMode.Broadside:
                foreach(var p in match.Combatants) ShipView(p);
                break;
        }
    }

    ModelRenderer Block(Vector3 pos,Vector3 size,Color tint,Rotation angle)
    {
        var prop=Place(board.Deck,pos,tint,size/board.Deck.Bounds.Size);
        prop.WorldRotation=angle;
        return prop;
    }
}
