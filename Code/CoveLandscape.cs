using System;
using static System.MathF;

internal sealed partial class CoveMesh
{
    const int Sand=0xffd685, Grass=0x70ca43, Stone=0x574559, Wood=0x894122, Gold=0xffb526;
    const int Red=0xf34235, Cream=0xfff1c7, Dark=0x25203b;
    void Landscape()
    {
        Beam(-X*4900-Z*109,X*4900-Z*109,9800,10,0x0885c8);
        Cone(-Z*104,1550,1550,1,0x0db7da,40,.75f);
        for(int i=0;i<1100;i++)
        {
            var p=new Vector3(R(-1900,1900),R(-1450,1450),-100);
            Beam(p,p+X*R(8,55),R(2,6),1,i%4==0?0xc0ffff:0x36d3ec);
        }
        Island(-120,-510,370,180,-20,Sand);
        Island(600,-480,240,151,-4,Sand);
        Island(840,75,275,410,52,0x985444);
        Island(394,467,260,178,71,Grass);
        Island(-300,502,291,182,90,Grass);
        Island(-795,115,230,301,35,Grass);
        Island(-515,-330,211,154,-10,Sand);
        Landmarks();
        Island(-962,-283,145,112,-8,0x646488);
        for(int i=0;i<5;i++)
        {
            var grave = new Vector3(-1051+i*36,-241+Sin(i*.8f)*30,-8);
            Beam(grave-X*13+Z*25,grave+X*13+Z*25,13,51,0x9392ab);
            Beam(grave-X*9-Y*8+Z*34,grave+X*9-Y*8+Z*34,4,5,Dark);
            Beam(grave-Y*8+Z*21,grave-Y*8+Z*43,4,5,Dark);
        }
    }

    void Island(float x,float y,float rx,float ry,float z,int color)
    {
        const int count=22;
        var middle=new Vector3(x,y,0);
        var rim=new Vector3[count];
        for(int i=0;i<count;i++) rim[i]=Rad(i*Tau/count)*new Vector3(rx,ry,0)*R(.91f,1.08f);
        void Band(float scale,float h,float next,float high,int tint)
        {
            for(int i=0;i<count;i++)
            {
                var a=rim[i]; var b=rim[(i+1)%count];
                var l=middle+Z*h; var u=middle+Z*high;
                Quad(l+a*scale,l+b*scale,u+b*next,u+a*next,tint);
            }
        }
        Band(1.34f,-102,1.23f,-101,0x1ed7d6);
        Band(1.23f,-101,1.16f,-99,0xb9ffff);
        Band(1.16f,-99,1.13f,-95,0x53e6dc);
        Band(1.13f,-95,1.04f,-78,0xffd88c);
        Band(1.04f,-78,.98f,z-26,color==Sand?0xe6a051:0x764346);
        Band(.98f,z-26,1,z-14,color==Grass?0x44993b:0xcd793a);
        Band(1,z-14,.96f,z,color);
        Band(.96f,z,0,z,color);
        for(int i=0;i<count;i+=2)
            Rock(middle+rim[i]*1.05f-Z*90,R(13,42),i%4==0?Stone:0xa26b58);
    }

    void Routes()
    {
        var points=BoardBuilder.Points;
        foreach(var (from,to) in BoardBuilder.Edges())
        {
            var a=points[from];
            var b=points[to];
            var dir=(b-a).Normal;
            var side=Vector3.Cross(Z,dir).Normal;
            int n=(int)((b-a).Length/19);
            for(int i=1;i<n;i++)
            {
                var p=Vector3.Lerp(a,b,(float)i/n)-Z*10;
                Beam(p-side*R(35,40),p+side*R(35,40), (b-a).Length/n-2,9,i%2==0?0xc4773c:0xedaa5e);
                foreach(int d in new[]{-1,1})
                {
                    var q=p+side*(d*29);
                    Cone(q+Z*4,2,2,2,Dark,5);
                }
            }
            foreach(int d in new[]{-1,1})
            {
                var l=a+side*33+dir*44-Z*16;
                var r=b+side*33-dir*44-Z*16;
                Beam(l,r,10,10,Wood);
                foreach(var k in new[]{l,r})
                {
                    Cone(k.WithZ(-103),9,7,k.z+125,Wood,7);
                    Cone(k+Z*16,8,8,5,Cream,7);
                    Cone(k+Z*22,7,6,3,0xffbb6a,7);
                }
                var mid=(l+r)/2+Z*10;
                Beam(l+Z*18,mid,3,3,0xf5c371);
                Beam(mid,r+Z*18,3,3,0xf5c371);
            }
            var arrow=(a+b)/2-Z*2;
            foreach(int d in new[]{-1,1}) Beam(arrow+dir*10,arrow-dir*6+side*d*14,7,3,Cream);
        }
        foreach(var p in points)
        {
            Cone(p.WithZ(-104),32,33,p.z+80,Wood);
            Cone(p-Z*25,48,57,12,Dark,16);
            Cone(p-Z*15,57,57,7,Gold,16);
        }
    }

    void Palm(float x,float y,float z,float h)
    {
        var p=new Vector3(x,y,z);
        var lean=Rad(R(0,Tau))*h*.32f;
        for(int i=0;i<8;i++)
        {
            var q=p+lean*(i*i/64f)+Z*h*i/8;
            Cone(q,h*.09f,h*.066f,h*.15f,i%2==0?Wood:0xb86028,7);
        }
        p+=lean+Z*h;
        for(int i=0;i<11;i++)
        {
            var dir=Rad(i*2.4f);
            var side=Vector3.Cross(Z,dir)*h*.135f;
            var edge=p+dir*h*R(.55f,.83f)+Z*h*(i<6?-.24f:.17f);
            var mid=(p+edge)*.5f+Z*h*.22f;
            var l=mid-side-Z*h*.08f;var r=mid+side-Z*h*.08f;
            int tint=i<6?0x079657:0x73dc28;
            Tri(p,l,mid,tint); Tri(mid,l,edge,tint);
            Tri(p,mid,r,0x33b733); Tri(mid,edge,r,0x33b733);
        }
        for(int i=0;i<3;i++) Rock(p+Rad(i*2.1f)*12-Z*20,10,0x6a2e19);
    }

    void Landmarks()
    {
        BeachDetails();
        Beacon();
        Volcano();
        Falls();
        Palm(-337,-578,-20,64); Palm(-96,-406,-20,80); Palm(4,-390,-20,79);
        Palm(545,-583,-4,75); Palm(760,-557,-4,49); Palm(521,-404,-4,130);
        Palm(-673,-341,-10,96); Palm(-518,-230,-10,46);
        Palm(-953,180,35,131); Palm(-955,22,35,70); Palm(-824,333,35,75);
        Palm(538,520,71,180); Palm(446,565,71,118); Palm(275,535,71,108);
        Palm(-470,565,90,150); Palm(-504,533,90,90); Palm(-179,595,90,120);
        for(int i=0;i<86;i++)
        {
            var p=Rad(R(0,Tau))*new Vector3(R(1150,1720),R(780,1380),0)-Z*109;
            Rock(p,R(22,112),i%2==0?0x48537c:0x657092);
            Rock(p+X*50,R(17,54),Stone);
        }
        foreach(var p in new Vector3[]{new(-23,-415,-20),new(60,-610,-20),new(620,-402,-4),
            new(-648,-292,-10),new(-763,159,35),new(-912,230,35),new(392,558,78),new(-266,575,90)})
        {
            for(int i=0;i<10;i++) Rock(p+Rad(i*2.4f)*R(5,59),R(17,35),i%3==0?0x9de538:0x1ca750);
            for(int i=0;i<7;i++) Rock(p+Rad(i*2.4f)*R(15,46)+Z*31,9,i%2==0?Gold:Red);
        }
    }
}
