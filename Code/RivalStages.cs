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
            case RivalMode.Broadside: GunDeck(); break;
            case RivalMode.Crown: RoyalCourt(); break;
            case RivalMode.Fuse: Clockworks(); break;
            case RivalMode.Ink: PaintDesk(); break;
            case RivalMode.Hill: LilyPond(); break;
            case RivalMode.Pearl: SunkenVault(); break;
            case RivalMode.Mines: VinylClub(); break;
        }
    }

    void GunDeck()
    {
        FloorStrip(0,3200,6200,-75,0x126599);
        for(int i=0;i<440;i++)
        {
            var p=X*R(-1500,1500)+Y*R(-1100,1500)-Z*72;
            Beam(p,p+X*R(18,103),5,2,i%5==0?Cream:0x28acc7);
        }
        Cone(-Z*72,690,801,66,Wood,20,.477f);
        for(int i=-8;i<=8;i++)
        {
            FloorStrip(i*31,686-Abs(i)*4,30,0,i%2==0?0xbb6634:0xd98645);
            foreach(int s in new[]{-1,1})
                Cone(X*s*626+Y*i*31,4,4,2,Dark);
        }
        foreach(int s in new[]{-1,1})
        {
            var end=X*s*674;
            Beam(end-Y*234+Z*17,end+Y*234+Z*17,41,48,0x6a2a27);
            Beam(end-Y*234+Z*44,end+Y*234+Z*44,43,9,Gold);
            for(int i=-3;i<=3;i++)
            {
                var basePos=X*i*175+Y*s*279;
                Beam(basePos-X*45+Z*10,basePos+X*45+Z*10,62,30,0x8c3323);
                Beam(basePos+Z*34,basePos+Y*s*94+Z*60,42,38,Dark);
                Beam(basePos+Y*s*76+Z*55,basePos+Y*s*87+Z*59,49,46,Gold);
                foreach(int d in new[]{-1,1}) Cone(basePos+X*d*58,13,12,39,Wood);
            }
            var mast=X*s*772;
            Cone(mast,21,14,244,Wood);
            Cone(mast+Z*238,18,3,23,Gold);
            Tri(mast+Z*226,mast+Z*146,mast+Z*190+X*s*104,Red);
        }
        Hoop(132,5,1,Gold);
        Hoop(116,2,1,Cream);
        for(int j=0;j<8;j++)
        {
            var d=Rad(j*Tau/8);
            Tri(d*(j%2==0?111:69)+Z*2,Vector3.Cross(Z,d)*19+Z*2,-Vector3.Cross(Z,d)*19+Z*2,Cream);
        }
    }

    void RoyalCourt()
    {
        FloorStrip(0,3500,6500,-95,0x47365e);
        FloorStrip(0,715,650,-4,Gold);
        for(int i=-6;i<=6;i++)
            for(int j=-2;j<=2;j++)
            {
                var p=X*i*100+Y*j*100-Z*7;
                Beam(p-X*49,p+X*49,98,14,(i+j)%2==0?0xffefcd:0xa98692);
            }
        FloorStrip(0,678,128,1,Gold);
        FloorStrip(0,678,113,2,0xa01453);
        for(int i=-5;i<=5;i++)
            Cone(X*i*110+Z*2,14,14,1,Gold,4);
        foreach(int side in new[]{-1,1})
        {
            FloorStrip(side*273,694,44,0,0x5c2f80);
            for(int i=-4;i<=4;i++)
            {
                var p=X*i*169+Y*side*317;
                float h=side<0?43:134;
                Cone(p,39,35,18,Gold,8);
                Cone(p+Z*18,25,22,h,Cream,12);
                Cone(p+Z*(h+18),37,36,13,Gold,8);
                Cone(p+Z*(h+31),27,1,34,0x974dc8,6);
                if(i<4) Beam(p+Z*24,p+X*169+Z*24,15,12,Gold);
            }
        }
        for(int i=-3;i<=3;i++)
        {
            var p=X*i*169+Y*365;
            Beam(p-X*67+Z*67,p+X*67+Z*67,16,134,0x732f82);
            Tri(p-X*67+Z*132,p+Z*195,p+X*67+Z*132,Gold);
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
                Cog(X*j*198+Y*side*(j%2==0?391:354)-Z*53,j%2==0?111:67,j%2==0?0xba6732:0x62768b);
        FloorStrip(0,652,510,-1,0x294456);
        for(int i=-6;i<=6;i++)
            for(int j=-2;j<=2;j++)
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
            for(int j=-2;j<=2;j++) Cog(X*s*726+Y*j*124-Z*27,56,Gold);
    }

    void PaintDesk()
    {
        for(int j=-20;j<=20;j++) FloorStrip(j*112,3000,113,-32,j%2==0?0x93532f:0xae6436);
        FloorStrip(0,673,541,-6,0xffe6a3);
        FloorStrip(0,644,487,-3,0x33244b);
        int[] paints={0xf53271,0xffbf22,0x57dcea,0x9341dd,0x50c75e};
        for(int i=0;i<5;i++)
        {
            var p=X*(i-2)*244+Y*325-Z*32;
            Cone(p,57,65,87,Cream,20);
            Cone(p+Z*12,60,64,52,paints[i],20);
            Cone(p+Z*87,56,56,2,paints[i],20);
            Beam(p+Z*84,p+Z*181+X*39,12,12,Wood);
            var spill=X*(2-i)*281-Y*337-Z*31;
            Cone(spill,53,53,4,paints[i],12,.74f);
            for(int d=0;d<13;d++)
            {
                var dot=spill+X*R(-127,127)+Y*R(-61,52);
                Cone(dot,13,R(6,23),4,paints[i],9);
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
