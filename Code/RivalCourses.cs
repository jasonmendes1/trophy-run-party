using static System.MathF;

internal sealed partial class CoveMesh
{
    void ReefCourse()
    {
        Beam(-Y*3200-Z*107,Y*13400-Z*107,15500,16,0x042c53);
        for(int j=-7;j<=130;j++)
        {
            var p=Y*j*80;
            Beam(p-X*350-Z*8,p+X*350-Z*8,80,16,j%2==0?0x16739b:0x187ea6);
            foreach(int s in new[]{-1,1})
            {
                var edge=p+X*338*s;
                Beam(edge-Y*40,edge+Y*40,16,12,0x53ffed);
                Beam(edge-X*51*s,edge-X*28*s+Y*35,9,5,0x4abfd6);
                if(j%3!=0) continue;
                var reef=p+X*s*R(540,895)-Z*101;
                Rock(reef,159,0x173e6b);
                for(int k=-2;k<=2;k++)
                {
                    var q=reef+Z*121+X*k*42;
                    float h=R(86,327);
                    Cone(q,18,11,h,0x1da2aa,7);
                    Cone(q+Z*h,46,16,36,k%2==0?0xe656c6:0x33ebdc,10);
                    Cone(q+Z*(h+36),16,2,11,0xfbe6a6,8);
                }
            }
            if(j%6!=0) continue;
            // Each rib arches from seabed to seabed, leaving the racing line open.
            for(int i=0;i<16;i++)
            {
                Vector3 Arch(int k)=>p+X*Cos(k*PI/16)*463+Z*Sin(k*PI/16)*459;
                Beam(Arch(i),Arch(i+1),31,30,i%4==0?0x63ffe5:0x21406d);
                Beam(Arch(i)-Y*18,Arch(i+1)-Y*18,7,9,0x61d8e6);
            }
        }
        for(int i=0;i<540;i++)
        {
            var q=Y*R(-600,11900)+X*(i%2==0?1:-1)*R(460,1600)+Z*R(0,810);
            Cone(q,5,9,8,0x90f7ff,7);
            Cone(q+Z*8,9,4,9,0x59dce9,7);
        }
    }

    void FurnaceCourse()
    {
        Beam(-Y*3200-Z*136,Y*13400-Z*136,15500,16,0xdc3619);
        for(int i=0;i<690;i++)
        {
            var p=X*R(-1970,1970)+Y*R(-600,11900)-Z*126;
            Beam(p,p+X*R(30,194),R(12,82),3,i%2==0?0xff901b:0xffce44);
        }
        for(int j=-6;j<=88;j++)
        {
            var p=Y*j*120;
            Beam(p-X*345-Z*13,p+X*345-Z*13,116,26,j%2==0?0x49405b:0x554966);
            foreach(int s in new[]{-1,1})
            {
                var edge=p+X*332*s;
                Beam(edge-Y*60,edge+Y*60,25,11,j%2==0?Gold:Dark);
                Beam(edge-X*s*48-Y*60,edge-X*s*48+Y*60,8,7,0xff653b);
                Cone(edge-X*s*18,6,6,4,0xb48876,6);
                if(j%3==0)
                {
                    var pylon=edge+X*s*113-Z*128;
                    Cone(pylon,93,67,221,Dark,8);
                    Cone(pylon+Z*164,79,79,31,Red,8);
                    Cone(pylon+Z*221,64,52,33,Gold,8);
                    Cone(pylon+Z*254,39,35,13,Dark,8);
                    for(int i=-1;i<=1;i++)
                        Cone(pylon+Z*267+Y*i*21,19,1,R(71,181),i==0?0xffdc42:0xff531e,7);
                }
                var rock=p+X*s*R(690,1420)-Z*126;
                float h=R(190,685);
                Cone(rock,195,94,h,0x42263b,7);
                Cone(rock+Z*h,97,65,21,0x894248,7);
            }
        }
    }
}
