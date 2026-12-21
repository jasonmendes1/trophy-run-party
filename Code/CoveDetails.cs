using static System.MathF;

internal sealed partial class CoveMesh
{
    void BeachDetails()
    {
        foreach(var p in new Vector3[]{new(-183,-617,-20),new(174,-601,-20),new(481,-419,-4),new(-618,-412,-10)})
        {
            // Alternating canvas panels and a contrasting scalloped edge.
            Cone(p,4,4,90,Wood,8);
            for(int i=0;i<12;i++)
            {
                var a=p+Rad(i*Tau/12)*51+Z*67;
                var b=p+Rad((i+1)*Tau/12)*51+Z*67;
                int tint=i%2==0?Cream:p.x<0?Red:0x148eff;
                Tri(p+Z*91,a,b,tint);
                Quad(a-Z*9,b-Z*9,b,a,tint);
            }
            Cone(p+Z*91,5,4,5,Gold);
            Beam(p-X*61-Y*33+Z*4,p-X*61+Y*38+Z*4,32,5,Cream);
            for(int i=0;i<4;i++) Beam(p-X*76+Y*(i*17-25)+Z*7,p-X*46+Y*(i*17-25)+Z*7,8,2,Red);
        }
        foreach(var p in new Vector3[]{new(975,-88,52),new(785,271,52),new(730,149,52),
            new(975,-186,52),new(857,356,52),new(677,-91,52)})
        {
            for(int i=0;i<7;i++)
            {
                var d=Rad(i*Tau/7);
                Rock(p+d*R(28,57),R(13,36),i%2==0?Stone:0x442f48);
                Beam(p,p+d*38,9,6,0xff621c);
            }
            Cone(p,29,25,5,Red);
            Cone(p+Z*5,22,18,3,Gold);
        }
        foreach(var p in new Vector3[]{new(403,531,71),new(-364,-336,-10)})
        {
            for(int i=0;i<17;i++) Cone(p+Rad(i*2.4f)*R(31,60),7,7,R(3,14),Gold,9);
        }
    }

    void CupChest()
    {
        var p=Vector3.Zero;
        Beam(p-X*31+Z*21,p+X*31+Z*21,40,42,Wood);
        Beam(p-X*33+Z*34,p+X*33+Z*34,44,6,Gold);
        foreach(int s in new[]{-1,1})
            Beam(p+X*s*22+Z*23-Y*22,p+X*s*22+Z*23+Y*22,6,44,Gold);
        Beam(p-Y*24+Z*29,p-Y*19+Z*29,12,16,Gold);
    }

    void Surf()
    {
        for(int i=0;i<82;i++)
        {
            var d=Rad(i*Tau/82);
            var p=new Vector3(-32,-53,-98)+d*new Vector3(249,113,0);
            p.y+=p.x*.27f;
            Rock(p+Rad(i)*R(1,16),R(6,16),i%2==0?0xc6ffff:0x52e7ed);
        }
        for(int i=0;i<80;i++)
        {
            float t=R(0,1);
            var p=new Vector3(R(-28,94),588-t*202,283-t*369);
            Beam(p,p-Y*10-Z*19,R(2,7),3,0xc3ffff);
        }
        for(int i=0;i<46;i++)
            Rock(new Vector3(R(-25,105),R(355,432),-102),R(19,55),0xdcffff);
    }
}
