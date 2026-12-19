using static System.MathF;

internal sealed partial class CoveMesh
{
    void Hoop(float r,float w,float h,int color,int count=48)
    {
        for(int i=0;i<count;i++)
        {
            var a=Rad(i*Tau/count);
            var b=Rad((i+1)*Tau/count);
            Quad(a*r+Z*h,b*r+Z*h,b*(r-w)+Z*h,a*(r-w)+Z*h,color);
        }
    }

    void Platform()
    {
        Cone(-Z*72,345,400,58,Dark,64);
        Cone(-Z*14,400,400,12,Gold,64);
        Cone(-Z*2,400,400,2,0x236097,64);
        Hoop(399,24,1,Red,64);
        Hoop(371,6,2,Cream,64);
        Hoop(265,4,2,0x55bad1,64);
        Hoop(117,5,2,Gold,64);
        for(int i=0;i<32;i++)
        {
            var a=Rad(i*Tau/32);
            var b=Rad((i+.5f)*Tau/32);
            Quad(a*399+Z*2,b*399+Z*2,b*375+Z*2,a*375+Z*2,Cream);
        }
        for(int i=0;i<8;i++)
        {
            var d=Rad(i*Tau/8);
            var side=Vector3.Cross(Z,d);
            Tri(d*95+Z*3,side*17+Z*3,-side*17+Z*3,i%2==0?Gold:Cream);
        }
    }

    void HazardPit(bool lava)
    {
        Beam(-X*2600-Z*170,X*2600-Z*170,5200,18,lava?0xda3311:0x102648);
        for(int i=0;i<620;i++)
        {
            var p=new Vector3(R(-1480,1480),R(-1080,1100),-158);
            if(lava)
            {
                Cone(p,R(9,65),R(10,58),R(1,8),i%3==0?0xffbc22:0xff6a00,7,.54f);
                if(i%11==0) Rock(p,R(10,40),Stone);
            }
            else Beam(p,p+X*R(9,53),3,3,i%4==0?0x5bc4ee:0x215987);
        }
        for(int i=0;i<64;i++)
        {
            var d=Rad(i*Tau/64);
            var p=d*new Vector3(865,690,0)-Z*175;
            Rock(p,R(50,148),i%2==0?Stone:Dark);
            if (i%4!=0) continue;
            Cone(p,34,21,186,Dark,8);
            Cone(p+Z*186,25,38,23,Gold,8);
            Cone(p+Z*209,31,2,62,lava?0xff7107:0x54faff,8);
        }
    }
    void Slab()
    {
        Beam(-X*43-Z*17,X*43-Z*17,86,24,0x493656);
        Beam(-X*43-Z*5,X*43-Z*5,86,10,0x777a9b);
        Beam(-X*39,X*39,78,3,0xb0c3d3);
        foreach(int i in new[]{-1,1})
        foreach(int j in new[]{-1,1})
            Cone(X*32*i+Y*32*j+Z*2,3,3,2,0x667293,6);
    }
    void Token(int value)
    {
        int baseColor=value==1?0xd56323:value==3?0x95a9c5:0xffad00;
        int rim=value==1?0xffb276:value==3?0xf0ffff:0xffea60;
        Cone(-Z*4,20,20,8,baseColor,20);
        Hoop(20,3,5,rim,20);
        for(int i=0;i<5;i++)
        {
            var a=Rad(i*Tau/5);
            var side=Vector3.Cross(Z,a);
            Tri(a*14+Z*6,side*5+Z*6,-side*5+Z*6,rim);
        }
    }
}
