using System;
using static System.MathF;
using Layer=CoveMesh.Layer;

internal sealed partial class CoveMesh
{
    void PierModel(Layer layer)
    {
        void Block(Vector3 p,float w,float d,float h,int color)
            => Beam(p-X*w/2,p+X*w/2,d,h,color);
        switch(layer)
        {
            case Layer.PierDeck:
                Block(-Z*93,4300,3000,12,0x087499);
                for(int i=0;i<460;i++)
                {
                    var p=new Vector3(R(-1600,1600),R(-1050,1050),-84);
                    Block(p,R(8,76),R(2,7),2,i%3==0?0x47c7cf:0x1686ac);
                }
                Block(-Z*37,1024,1024,58,0x16304c);
                for(int i=0;i<PowderPier.Count;i++)
                {
                    var p=PowderPier.Center(i);
                    var center=new Vector3(-p.y,p.x,-5);
                    for(int j=-1;j<=1;j++)
                        Block(center+Y*j*29,87,28,10,i%2==0?0x4ea6ae:0x4093a4);
                }
                foreach(int s in new[]{-1,1})
                {
                    Block(X*s*503,18,1020,20,Gold);
                    Block(Y*s*503,1020,18,20,Gold);
                    for(int j=-5;j<=5;j++)
                    {
                        var a=X*s*508+Y*j*100;
                        var b=Y*s*508+X*j*100;
                        foreach(var p in new[]{a,b})
                        {
                            Cone(p,14,14,22,Dark);
                            Cone(p+Z*22,14,12,5,Cream);
                        }
                    }
                }
                break;
            case Layer.PierPost:
                Block(Z*16,80,80,32,0x152942);
                Block(Z*34,74,74,7,0x627598);
                Cone(Z*37,32,27,9,0x233555,8);
                Cone(Z*46,21,21,6,0x426081,8);
                Cone(Z*52,8,7,3,Gold,6);
                break;
            case Layer.PierCrate:
                Block(Z*24,75,75,48,0x83371b);
                for(int j=-2;j<=2;j++) Block(Z*48+X*j*13,12,63,4,0xd97527);
                foreach(int s in new[]{-1,1})
                {
                    Block(Z*51+X*s*33,9,74,6,0xffbd5b);
                    Block(Z*51+Y*s*33,74,9,6,0xffbd5b);
                    Beam(new(-28,-28*s,52),new(28,28*s,52),8,5,0xffcb71);
                    Block(Z*23+X*s*32,9,78,46,0xd68030);
                }
                break;
            case Layer.PierBomb:
                Cone(Z*2,15,30,18,0x101429,16);
                Cone(Z*20,30,25,17,0x212742,16);
                Cone(Z*37,25,12,10,0x343e5c,16);
                Cone(Z*47,11,11,7,Gold);
                Beam(Z*53,Z*66+X*11,5,5,Cream);
                Cone(Z*61+X*12,9,3,13,0xff4915);
                Hoop(43,7,8,0xff3215);
                break;
            case Layer.PierSpeed:
            case Layer.PierExtra:
                bool speed=layer==Layer.PierSpeed;
                Cone(Vector3.Zero,31,31,9,Dark,12);
                Cone(Z*9,30,27,5,speed?0x00ed9e:0xff528c,12);
                if(speed)
                    foreach(int s in new[]{-1,1})
                    {
                        var p=Z*16+X*s*10;
                        Beam(p-X*6-Y*13,p+X*4,7,3,0xffffff);
                        Beam(p+X*4,p-X*6+Y*13,7,3,0xffffff);
                    }
                else
                {
                    Block(Z*16,36,10,3,0xffffff);
                    Block(Z*16,10,36,3,0xffffff);
                }
                break;
            case Layer.PierHeat:
                foreach(int s in new[]{-1,1})
                {
                    Block(Z*3+X*s*39,6,83,3,0xff3411);
                    Block(Z*3+Y*s*39,83,6,3,0xff3411);
                }
                break;

            case Layer.PierFlood:
                Block(Z*8,90,90,14,0x075085);
                Block(Z*16,67,5,2,0x3daacc);
                Block(Z*16+Y*18,38,4,2,0x3daacc);
                break;
        }
    }
}

public sealed partial class BoardView
{
    readonly HashSet<int> pierWarnings=new();
    Model[] pierBlast;
    static Model[] LoadPierBlast()
    {
        var frames=FileSystem.Mounted.ReadJson<MeshBake[]>("ui/pier/blast.json");
        var material=Material.Load("materials/default/vertex_color.vmat");
        var bounds=new BBox(new(-64,-64,-16),new Vector3(64,64,110));
        return frames.Select(frame=>new CoveMesh().BuildBake(material,frame,bounds)).ToArray();
    }
    void DrawPier()
    {
        ViewCamera.WorldRotation=Rotation.From(76,0,0);
        ViewCamera.WorldPosition=ArenaCenter-Vector3.Forward*32-ViewCamera.WorldRotation.Forward*1660;
        Place(Asset(Layer.PierDeck),Vector3.Zero,Color.White,Vector3.One);
        var map=match.Pier;
        if(map.Count!=PowderPier.Count) return;
        pierBlast??=LoadPierBlast();
        pierWarnings.Clear();
        for(int i=0;i<map.Count;i++)
            if(map[i].Fuse>0 && map[i].Fuse-Time.Now<.78f) PowderPier.Footprint(map,i,pierWarnings);
        float pulse=1+.22f*Sin(Time.Now*22);
        for(int i=0;i<map.Count;i++)
        {
            var c=map[i];
            var pos=PowderPier.Center(i);
            if(c.Fire>Time.Now)
            {
                float progress=1-(c.Fire-Time.Now)/PowderPier.FireSeconds;
                int frame=Math.Clamp((int)(progress*pierBlast.Length),0,pierBlast.Length-1);
                Place(pierBlast[frame],pos,Color.White*(frame<9?2.3f:1.35f),Vector3.One)
                    .WorldRotation=Rotation.FromYaw(i*137);
                continue;
            }
            if(c.Tile!=PierTile.Deck)
            {
                var layer=c.Tile switch {
                    PierTile.Bollard=>Layer.PierPost, PierTile.Crate=>Layer.PierCrate,
                    PierTile.Boots=>Layer.PierSpeed, PierTile.Powder=>Layer.PierExtra, _=>Layer.PierFlood
                };
                bool pickup=c.Tile is PierTile.Boots or PierTile.Powder;
                Place(Asset(layer),pos+(pickup?Vector3.Up*(16+6*Sin(Time.Now*6)):Vector3.Zero),
                    Color.White*(pickup?1.5f:1),Vector3.One);
            }
            if(c.Fuse>0) Place(Asset(Layer.PierBomb),pos,Color.White,Vector3.One*(c.Fuse-Time.Now<.78f?pulse:1));
            if(c.Tile!=PierTile.Flood && (pierWarnings.Contains(i) || Time.Now-match.PierStart>PowderPier.Tide(PowderPier.Ring(i))-2.3f))
                Place(Asset(Layer.PierHeat),pos,Color.White*(pulse*2),Vector3.One);
        }
        foreach(var p in match.Combatants)
            if(!p.Eliminated)
            {
                Disc(p.ArenaPosition+Vector3.Up*2,81,p==match.LocalPlayer?Color.White:p.ColorTint);
                Disc(p.ArenaPosition+Vector3.Up*4,68,p.ColorTint);
            }
    }
}
