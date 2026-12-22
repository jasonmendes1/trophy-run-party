using System;
using static System.MathF;

internal sealed partial class CoveMesh
{
    void KrakenMaw()
    {
        const int jade=0x45e1c4, slate=0x172433;
        FloorStrip(0,3200,6200,-70,0x075062);
        for(int i=0;i<460;i++)
        {
            var p=X*R(-1500,1500)+Y*R(-950,950)-Z*68;
            Beam(p,p+X*R(8,65),R(2,7),2,i%8==0?jade:0x11818b);
        }
        const float w=LarvaRoutes.EdgeY,h=LarvaRoutes.EdgeX;
        Beam(-X*(w+20)-Z*40,X*(w+20)-Z*40,2*h+40,72,slate);
        FloorStrip(0,w+9,2*h+18,-2,Gold);
        const int rows=12;
        for(int j=0;j<rows;j++)
        {
            float y=(j+.5f)*2*h/rows-h;
            for(float x=-w;x<w;)
            {
                float end=Min(w,x+(x==-w && j%2==0?65:130));
                Beam(X*(x+1)+Y*y-Z*1,X*(end-1)+Y*y-Z*1,2*h/rows-2,2,
                    R(0,1)<.5f?0x53646d:0x5b6b72);
                x=end;
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Beam(-X*w+Y*h*s+Z*6,X*w+Y*h*s+Z*6,14,16,slate);
            Beam(-Y*h+X*w*s+Z*6,Y*h+X*w*s+Z*6,14,16,slate);
            for(int i=-5;i<=5;i++)
            {
                var basePos=X*i*(w-40)/5+Y*s*(h+20);
                Cone(basePos,19,14,14,Gold,8);
                Cone(basePos+Z*14,13,1,39+(i%2==0?24:0),Cream,8);
            }
            for(int i=-1;i<=1;i++)
            {
                var root=X*(i*410+s*85)+Y*s*(h+137)-Z*68;
                for(int k=0;k<23;k++)
                {
                    float t=k/22f,a=t*PI*1.6f,r=54-43*t;
                    var p=root+X*s*(110*Sin(a)+75*t)+Y*s*47*Cos(a)+Z*180*t;
                    Cone(p,r,r*.93f,26,0x7837a8,12);
                    if(k%2==0)
                    {
                        var lip=p-Y*s*r*.7f+Z*24;
                        Cone(lip,r*.34f,r*.41f,6,0xff85ad,9);
                        Cone(lip+Z*6,r*.22f,r*.22f,1,0x82295c,8);
                    }
                }
            }
        }
        // Recessed drain channels and iron grates run underneath the bulkheads.
        for(int s=-1;s<=1;s+=2)
        {
            var a=Y*(LarvaRoutes.Cell*s);
            Beam(a-X*w,a+X*w,11,1,slate);
            Beam(a-X*w+Z,a+X*w+Z,3,1,0x96673b);
            for(int i=-2;i<=2;i++)
            {
                var grate=X*(i*2*LarvaRoutes.Cell)+a+Z*2;
                Beam(grate-X*32,grate+X*32,27,2,slate);
                for(int j=-4;j<=4;j++)
                {
                    var bar=grate+X*(j*7)+Z*2;
                    Beam(bar-Y*12,bar+Y*12,3,2,0x73808a);
                }
            }
            // Mooring lines and signal lamps sit outside the running lanes.
            for(int i=-2;i<=2;i++)
            {
                var post=X*(w+15)*s+Y*i*160;
                Cone(post,19,17,52,slate,8);
                Cone(post+Z*52,18,18,5,Gold,8);
                Cone(post+Z*57,12,10,11,jade,8);
                if(i==2)continue;
                var mid=post+Y*80+Z*24;
                Beam(post+Z*45,mid,6,6,slate);
                Beam(mid,post+Y*160+Z*45,6,6,slate);
            }
        }

        foreach(var wall in LarvaRoutes.Walls)
        {
            var p=Local(new Vector3(wall.X,wall.Y,0));
            bool horizontal=wall.Width>wall.Depth;
            var axis=horizontal?X:Y;
            float half=Max(wall.Width,wall.Depth)*.5f,depth=Min(wall.Width,wall.Depth);
            float top=wall.Height+(horizontal?0:1);
            void Band(float inset,float z,float height,int tint)
            {
                var mid=p+Z*(z+height*.5f);
                Beam(mid-axis*(half-inset),mid+axis*(half-inset),depth-2*inset,height,tint);
            }
            Band(-4,0,6,0x26323e);
            Band(0,6,top-16,slate);
            Band(1,top-10,4,0xb67e43);
            Band(0,top-6,6,0x364353);
            Band(3,top,2,0x899392);
            var cap=p+Z*(top+3);
            int panels=half>100?4:2;
            for(int i=0;i<panels;i++)
            {
                var plate=cap+axis*((i+.5f)*2*half/panels-half);
                var extent=axis*(half/panels-3);
                Beam(plate-extent,plate+extent,15,2,0x455362);
                foreach(int s in new[]{-1,1})
                    Cone(plate+axis*s*(half/panels-9)+Z,3,3,2,Gold,6);
            }
            // Small inset lanterns leave the ends of the walls clear at junctions.
            Beam(cap-axis*15+Z*2,cap+axis*15+Z*2,11,3,slate);
            Beam(cap-axis*11+Z*4,cap+axis*11+Z*4,5,2,jade);
        }
    }
}

public sealed partial class BoardView
{
    void MawEffects()
    {
        float pulse=Sin(Time.Now*4);
        for(int s=-1;s<=1;s+=2)
            for(int i=-2;i<=2;i++)
                Disc(new Vector3(i*160,s*(LarvaRoutes.EdgeY+15),70),17+3*pulse,new Color(.12f,1.7f,1.1f),7);
    }
}
