using static System.MathF;

internal sealed partial class CoveMesh
{
    void Beacon()
    {
        var p=new Vector3(-686,79,35);
        Cone(p,86,75,27,Stone);
        for(int i=0;i<5;i++) Cone(p+Z*(27+i*45),62-i*5,57-i*5,45,i%2==0?Cream:Red,14);
        Cone(p+Z*252,46,62,18,Dark,14);
        Cone(p+Z*270,35,35,56,0xffdd37);
        for(int i=0;i<10;i++)
        {
            var q=p+Rad(i*Tau/10)*36+Z*270;
            Cone(q,4,4,57,Dark,5);
            var a=p+Rad(i*Tau/10)*59+Z*270;
            var b=p+Rad((i+1)*Tau/10)*59+Z*270;
            Cone(a,3,3,26,Dark,5);
            Beam(a+Z*26,b+Z*26,4,4,Dark);
        }
        Cone(p+Z*326,54,10,53,Red);
        Cone(p+Z*379,7,3,38,Gold);
        for(int i=0;i<3;i++)
            Beam(p-Y*(60-i*10)+Z*(52+i*87),p-Y*(67-i*10)+Z*(52+i*87),22,33,Dark);
    }

    void Volcano()
    {
        var p=new Vector3(935,165,69);
        Cone(p,182,124,111,0x552d43,13);
        Cone(p+Z*111,124,89,116,0x3e2943,13);
        Cone(p+Z*227,89,71,16,Red,13);
        Cone(p+Z*243,71,53,4,0xffbf13,13);
        for(int i=0;i<13;i++)
        {
            var d=Rad(i*Tau/13);
            var a=p+d*84+Z*241;
            var b=p+d*125+Z*110;
            var c=p+d*185;
            Beam(a,b,24,16,0xff4916);
            Beam(a+d*9,b+d*9,8,7,Gold);
            if(i%2==0) Beam(b,c,17,14,0xff5d0c);
            Rock(c,R(23,51),Stone);
            Rock(p+Z*R(245,339)+d*R(12,75),R(6,20),i%2==0?Gold:Red);
        }
        for(int i=0;i<7;i++)
            Rock(p+Z*(345+i*27)+X*(i*16),R(25,49),i%2==0?0x756184:0x9d87a0);
    }

    void Falls()
    {
        for(int i=-4;i<=4;i++)
        {
            var p=new Vector3(32+i*51,665-Abs(i)*19,-97);
            float h=405-Abs(i)*31+R(-27,27);
            Cone(p,83,56,h,0x7d5963,7);
            Cone(p+Z*h,61,55,22,Grass,7);
        }
        for(int i=-3;i<=3;i++)
        {
            var p=new Vector3(34+i*22,604,295-Abs(i)*9);
            var q=p.WithY(402).WithZ(-98);
            Beam(p,q,24,13,i%2==0?0x4eedff:0x149feb);
            Beam(p,p+Y*90,24,13,0x35ccff);
            for(int j=0;j<5;j++) Rock(q+new Vector3(R(-12,12),R(-32,14),0),R(17,45),0xd6ffff);
        }
    }

    void Ship()
    {
        var origin=new Vector3(-32,-53,-94);
        Vector3 Point(float x,float y,float z) => origin+new Vector3(x-y*.27f,y+x*.27f,z);
        float[] widths={0,76,100,100,81,0};
        for(int i=0;i<5;i++)
        {
            float x=-243+i*96;
            var a=Point(x,-widths[i],94);
            var b=Point(x+96,-widths[i+1],94);
            var c=Point(x+96,widths[i+1],94);
            var d=Point(x,widths[i],94);
            Quad(a,b,c,d,0xcb7839);
            foreach(int side in new[]{-1,1})
            {
                var l=Point(x,widths[i]*side,94);
                var r=Point(x+96,widths[i+1]*side,94);
                for(int j=0;j<5;j++)
                {
                    float scale=1-j*.064f;
                    var u=origin+(l-origin)*scale-Z*j*15;
                    var v=origin+(r-origin)*scale-Z*j*15;
                    Beam(u,v,19,23,j==0?Gold:j==2?Wood:0x59273a);
                }
                Beam(l+Z*20,r+Z*20,7,7,Wood);
                Cone(l,6,6,23,Wood,6);
                if(i>0 && i<4)
                    Beam((l+r)*.5f-Z*34,(l+r)*.5f-Z*34+Y*side*39,19,18,Dark);
            }
        }
        Beam(Point(160,0,96),Point(317,0,137),12,12,Wood);
        foreach(int mast in new[]{-110,84})
        {
            float h=mast<0?414:354;
            var p=Point(mast,0,0);
            Cone(p+Z*94,10,6,h-94,Wood);
            Cone(p+Z*(h-33),14,25,18,Gold);
            var peak=p+Z*h;
            var flag=peak-X*87+Z*17;
            Quad(peak,flag,flag+Z*47,peak+Z*47,Dark);
            Quad(peak+Z*47,flag+Z*47,flag,peak,Dark);
            Beam(peak-Z*12,peak+Z*55,7,7,Wood);
            Beam(peak-X*40+Z*21,peak-X*40+Z*41,20,6,Cream);
            var axis=new Vector3(.92f,-.40f,0);
            var forward=new Vector3(.40f,.92f,0);
            for(int row=0;row<2;row++)
            {
                var yard=peak-Z*(49+row*104);
                float span=row==0?70:96;
                Beam(yard-axis*(span+16),yard+axis*(span+16),10,10,Wood);
                Vector3 Sail(float t,float v) => yard+axis*(t*(span+10*v))-Z*(v*94)-forward*Sin(v*PI)*24;
                for(int j=0;j<7;j++)
                for(int k=0;k<6;k++)
                {
                    float u=j/3.5f-1,v=k/6f;
                    var a=Sail(u,v);var b=Sail(u+1/3.5f,v);
                    var c=Sail(u+1/3.5f,v+1/6f);var d=Sail(u,v+1/6f);
                    int cloth=j%2==0?Red:Cream;
                    Quad(a,b,c,d,cloth);
                    Quad(d,c,b,a,cloth);
                }
            }
            foreach(int side in new[]{-1,1}) Beam(peak-Z*24,Point(mast+side*96,side*76,95),3,3,Wood);
        }
    }
}
