using static System.MathF;

internal sealed partial class CoveMesh
{
    // Stage X goes across the screen, Y goes away from the camera.
    void FloorStrip(float y,float span,float depth,float top,int color)
        => Beam(-X*span+Y*y+Z*(top-9),X*span+Y*y+Z*(top-9),depth,18,color);

    void RivalStage(RivalMode mode)
    {
        scale=1;
        switch(mode)
        {
            case RivalMode.Broadside:
                FloorStrip(0,3200,6200,-6,0x126599);
                for(int i=0;i<470;i++)
                {
                    var p=X*R(-1360,1360)+Y*R(-1040,1040)-Z*4;
                    Beam(p,p+X*R(12,86),4,2,i%5==0?Cream:0x28acc7);
                }
                foreach(var reef in RivalGame.Reefs)
                {
                    var p=Y*reef.x-X*reef.y;
                    Cone(p-Z*5,94,83,10,Sand,18);
                    Rock(p,63,Stone);
                    Palm(p.x+29,p.y,5,109);
                }
                for(int i=-8;i<=8;i++)
                    foreach(int s in new[]{-1,1})
                    {
                        Cone(X*i*99+Y*457*s,13,9,24,Red);
                        if(Abs(i)<=4)Cone(X*792*s+Y*i*99,13,9,24,Cream);
                    }
                break;
            case RivalMode.Crown: RoyalCourt(); break;
            case RivalMode.Fuse: Clockworks(); ParkourMesh(); break;
            case RivalMode.Ink: PaintDesk(); break;
            case RivalMode.Hill: LilyPond(); break;
            case RivalMode.Pearl: SunkenVault(); break;
            case RivalMode.Mines: VinylClub(); break;
        }
    }

    void ParkourMesh()
    {
        foreach(var l in RivalGame.Layout(true))
        {
            var p=Y*l.X-X*l.Y;
            void Slab(float h,float depth,float inset,int color)
            {
                var a=X*(l.Width/2-inset);
                var b=p+Z*(h-depth*.5f);
                Beam(b-a,b+a,l.Depth-inset*2,depth,color);
            }
            Slab(l.Height-9,l.Height-9,3,0x183049);
            Slab(l.Height-3,8,0,Gold);
            Slab(l.Height,4,5,0x6a8b99);
            for(int i=-1;i<=1;i++) Cone(p+X*i*26+Z*l.Height,5,5,2,Dark,8);
        }
    }

    void RoyalCourt()
    {
        FloorStrip(0,3500,6500,-121,0x35336a);
        for(int j=0;j<320;j++)
        {
            var p=X*R(-1500,1500)+Y*R(-1100,1100)-Z*109;
            Cone(p,3,3,2,j%4==0?Gold:0x8d8ae6,4);
        }
        // The rim and the host's walkable boundary use the same polar curve.
        const int steps=160;
        Vector3 Edge(int i,float inset)
        {
            float a=i*Tau/steps;
            return Local(Rad(a)*(RivalGame.Shore(a)-inset));
        }
        for(int i=0;i<steps;i++)
        {
            var a=Edge(i,0);var b=Edge(i+1,0);
            var u=Edge(i,19);var v=Edge(i+1,19);
            Quad(a-Z*118,b-Z*118,b,a,i%4==0?0x703955:0x9a4f73);
            Quad(a,b,v,u,Gold);
            Tri(Vector3.Zero,u,v,i/10%2==0?0xf9dfc2:0xffedcd);
            Beam(a+Z*11,b+Z*11,7,9,0xb46931);
            if(i%5==0) Cone(a,11,9,21,Gold,8);
            if(i%40==20)
            {
                var tower=a+a.Normal*66-Z*119;
                Cone(tower,74,63,181,0xecccb0,16);
                Cone(tower+Z*181,71,71,11,Gold,16);
                Cone(tower+Z*192,71,1,102,0x9e2866,16);
                Cone(tower+Z*291,8,2,26,Gold,8);
            }
        }
        foreach(var l in RivalGame.Layout(false))
        {
            var basePos=Local(new Vector3(l.X,l.Y,0));
            float r=l.Width*.5f;
            int color=l.Height==RivalGame.Summit?Gold:l.Height==RivalGame.StepUp?0xed5987:0x814bdd;
            Cone(basePos,r,r,l.Height-14,0x7d4869,32);
            for(int k=0;k<12;k++)
                Cone(basePos+Rad(k*Tau/12)*(r-5),7,8,l.Height-12,0xffd5a5,8);
            var roof=basePos+Z*l.Height;
            Cone(roof-Z*14,r,r,10,Gold,48);
            Cone(roof-Z*4,r,r,4,color,48);
            for(int k=0;k<l.Height/RivalGame.StepUp;k++)
                Cone(roof+X*(k-(l.Height/RivalGame.StepUp-1)*.5f)*30,12,12,1,Cream,4);
        }
    }

    void Cog(Vector3 p,float radius,int color)
    {
        Cone(p,radius,radius,13,color,32);
        for(int k=0;k<16;k++)
        {
            var d=Rad(k*Tau/16);
            Beam(p+d*radius*.92f+Z*7,p+d*radius*1.14f+Z*7,radius*.21f,13,color);
            if(k%2==0) Cone(p+d*radius*.69f+Z*13,radius*.13f,radius*.13f,2,Dark,8);
        }
        Cone(p+Z*13,radius*.32f,radius*.28f,19,Dark,8);
        Cone(p+Z*32,radius*.16f,radius*.16f,6,Gold,8);
    }

    void Clockworks()
    {
        FloorStrip(0,3200,6100,-100,0x241c2f);
        for(int j=-5;j<=5;j++)
            foreach(int side in new[]{-1,1})
                Cog(X*j*198+Y*side*(j%2==0?563:536)-Z*53,j%2==0?111:67,j%2==0?0xba6732:0x62768b);
        FloorStrip(0,785,890,-1,0x294456);
        for(int i=-7;i<=7;i++)
            for(int j=-4;j<=4;j++)
            {
                var p=X*i*99+Y*j*99-Z*5;
                Beam(p-X*48,p+X*48,96,10,0x466273);
                Cone(p+X*39+Y*39+Z*5,4,4,2,Gold,6);
            }
        Cone(-Z*3,229,229,4,0x1e273c,64);
        Hoop(232,11,2,0xff963a,64);
        for(int i=0;i<60;i++)
        {
            var d=Rad(i*Tau/60);
            Beam(d*(i%5==0?170:196)+Z*2,d*212+Z*2,i%5==0?11:4,2,i%5==0?Gold:Cream);
        }
        foreach(int s in new[]{-1,1})
            for(int j=-2;j<=2;j++) Cog(X*s*851+Y*j*124-Z*27,56,Gold);
    }

    void PaintDesk()
    {
        for(int j=-20;j<=20;j++) FloorStrip(j*112,3000,114,-32,j%2==0?0x93532f:0xae6436);
        const int edge=RivalGame.InkEdge;
        FloorStrip(0,edge+36,2*(edge+36),-10,0x482039);
        FloorStrip(0,edge+30,2*(edge+30),-6,0xffe6a3);
        FloorStrip(0,edge+6,2*(edge+6),-3,0x33244b);
        int[] paints={0xf53271,0xffbf22,0x57dcea,0x50c75e};
        for(int i=0;i<4;i++)
        {
            var side=X*(i<2?-1:1);
            var end=Y*(i%2==0?-1:1);
            var corner=(side+end)*(edge+18);
            Cone(corner-Z*6,10,9,6,Dark,12);
            Cone(corner,7,7,2,Gold,12);
            var p=side*570+end*319-Z*32;
            Cone(p,57,65,87,Cream,20);
            Cone(p+Z*12,60,64,52,paints[i],20);
            Cone(p+Z*87,56,56,2,paints[i],20);
            Beam(p+Z*84,p+Z*181+side*39,12,12,Wood);
            var spill=side*606+end*238-Z*31;
            Cone(spill,53,53,4,paints[i],12,.74f);
            for(int d=0;d<13;d++)
            {
                var dot=spill+side*(Sin(d*2.4f)*98)+end*(Cos(d*2.4f)*68);
                Cone(dot,9,5+d%5*2,4,paints[i],9);
            }
        }
        foreach(int s in new[]{-1,1})
            for(int j=-1;j<2;j++)
            {
                var p=X*s*(744+j*51)-Z*12;
                Beam(p-Y*155,p+Y*166,35,35,paints[j+2]);
                Beam(p+Y*167,p+Y*207,28,28,Cream);
                Beam(p+Y*207,p+Y*220,13,13,Dark);
            }
    }

    void LilyPond()
    {
        FloorStrip(0,3600,6000,-43,0x167476);
        for(int i=0;i<170;i++)
        {
            var p=X*R(-1490,1490)+Y*R(-1050,1050)-Z*41;
            Cone(p,53,R(19,72),4,0x329e94,12,.49f);
            if(i%4!=0 || (Abs(p.x)<730 && Abs(p.y)<325)) continue;
            Cone(p,54,49,9,0x73bc4d,10);
            for(int j=0;j<7;j++) Cone(p+Rad(j*Tau/7)*18+Z*9,13,5,20,0xff82b6,6);
            Cone(p+Z*14,12,8,24,Gold);
        }
        Cone(-Z*42,897,849,41,0x91ce41,48,.47f);
        Cone(-Z*3,838,825,3,0x52a945,48,.46f);
        Beam(-X*813-Z*2,X*813-Z*2,11,6,0xaad949);
        for(int i=-5;i<=5;i++)
            foreach(int s in new[]{-1,1})
            {
                var p=X*i*115;
                Beam(p,p+X*111+Y*s*(304-Abs(i)*28),6,2,0x83c74b);
            }
    }

    void SunkenVault()
    {
        FloorStrip(0,3300,6500,-85,0x084a6d);
        FloorStrip(0,652,507,-2,0x32576f);
        for(int i=-7;i<=7;i++)
            for(int j=-3;j<=3;j++)
            {
                var p=X*i*87+Y*j*71-Z*6;
                Beam(p-X*42,p+X*42,69,12,(i+j)%2==0?0x51979b:0x43888e);
            }
        foreach(int s in new[]{-1,1})
        {
            for(int j=-6;j<=6;j++)
            {
                var p=X*j*117+Y*s*302-Z*71;
                Rock(p,91,0x215276);
                int coral=j%2==0?0xff715d:0x9a6eed;
                for(int k=-2;k<=2;k++)
                {
                    var q=p+Z*65+X*k*16;
                    var tip=q+Z*R(44,108)+X*k*11;
                    Beam(q,tip,13,14,coral);
                    Beam(q+(tip-q)*.47f,tip-X*24,9,10,coral);
                }
            }
            for(int j=-2;j<=2;j++)
            {
                var p=X*s*716+Y*j*128-Z*74;
                float h=R(115,192);
                Cone(p,51,43,h,0x76afb1,9);
                Cone(p+Z*h,56,55,18,Gold,9);
                Cone(p+Z*(h+18),39,9,20,0x62ffff,8);
            }
        }
    }

    void VinylClub()
    {
        FloorStrip(0,3400,5500,-68,0x190f31);
        for(int j=-8;j<=8;j++) FloorStrip(j*30,645,27,-1,0x452664);
        for(int j=-21;j<=21;j++)
            Beam(X*j*30-Y*254-Z*2,X*j*30+Y*254-Z*2,2,3,0xa556d4);
        for(int i=-1;i<=1;i++)
        {
            var p=X*i*422;
            Cone(p-Z*3,200,200,4,0x201838,64);
            for(int j=0;j<7;j++) Cone(p+Z*(1+j*.12f),192-j*18,192-j*18,.1f,j%2==0?0x363158:0x19142f,64);
            Cone(p+Z*2,63,63,1,i==0?0xff3694:0x2ccddc,32);
            Cone(p+Z*3,13,13,1,Dark,16);
        }
        foreach(int s in new[]{-1,1})
        {
            FloorStrip(260*s,655,9,1,0x40fafe);
            for(int j=-1;j<=1;j++)
            {
                var p=X*s*741+Y*j*181;
                Beam(p-X*78,p+X*78,164,92,0x312945);
                Cone(p+Z*46,72,61,8,0xfa39ba,32);
                Cone(p+Z*54,57,38,4,Dark,32);
                Cone(p+Z*58,29,25,9,0x3efaff,20);
            }
        }
    }
}
