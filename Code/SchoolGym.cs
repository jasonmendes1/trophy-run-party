using System;

// Gym dimensions are inches. Map back through CoveMesh.Axis so +X runs down court.
internal sealed partial class CoveMesh
{
    void SchoolGym()
    {
        const int navy=0x142c51, red=0xc62d42, white=0xfff8de, steel=0x63778a, gold=0xffb538;
        Vector3 P(float x,float y,float z)=>new(-y,x,z);
        void Box(float x,float y,float z,float dx,float dy,float dz,int color)
            => Beam(P(x-dx/2,y,z),P(x+dx/2,y,z),dy,dz,color);
        void Rod(Vector3 start,Vector3 end,float width,int color)=>Beam(start,end,width,width,color);
        void Stripe(float x,float y,float dx,float dy,float z,int color)
            => Quad(P(x-dx/2,y-dy/2,z),P(x+dx/2,y-dy/2,z),P(x+dx/2,y+dy/2,z),P(x-dx/2,y+dy/2,z),color);
        void Arc(float x,float y,float r,float w,float z,int color,float start=0,float span=MathF.Tau)
        {
            Vector3 At(float a,float radius)=>P(x+MathF.Cos(a)*radius,y+MathF.Sin(a)*radius,z);
            for(int i=0;i<64;i++)
            {
                float a=start+span*i/64,b=start+span*(i+1)/64;
                if(w==r) Tri(P(x,y,z),At(a,r),At(b,r),color);
                else Quad(At(a,r-w),At(a,r),At(b,r),At(b,r-w),color);
            }
        }

        // Stagger the maple seams, with a dark apron beyond the playing lines.
        Stripe(0,0,1140,860,-.15f,navy);
        int[] maple={0xeac189,0xe3b373,0xf2c98e,0xe8b97c,0xebb979,0xe3ae6a};
        for(int j=0;j<100;j++)
            for(float x=-504-(j%3)*49;x<504;x+=158)
            {
                float l=MathF.Max(-504,x),r=MathF.Min(504,x+158);
                if(r-l>.2f) Stripe((l+r)/2,-297+j*6,r-l-.1f,5.94f,0,maple[random.Next(maple.Length)]);
            }
        Stripe(0,0,3,601,.32f,navy);
        Arc(0,0,75,4,.46f,navy);
        Arc(0,0,60,60,.55f,navy);
        Arc(0,0,55,3,.65f,gold);
        // Adjacent points share a valley so their painted faces never overlap.
        var hub=Z*.8f;
        Vector3 Valley(int i)=>hub+Rad(((i+8)%8+.5f)*MathF.PI/4)*15;
        for(int i=0;i<8;i++)
        {
            var tip=hub+Rad(i*MathF.PI/4)*(i%2==0?49:29);
            Tri(hub,tip,Valley(i),white);
            Tri(hub,Valley(i-1),tip,red);
        }
        foreach(int s in new[]{-1,1})
        {
            int paint=s>0?red:navy;
            Stripe(505*s,0,3,604,.3f,white);
            Stripe(0,301*s,1012,3,.3f,white);
            Stripe(390*s,0,228,144,.29f,paint);
            Stripe(276*s,0,3,144,.5f,white);
            Arc(276*s,0,72,3,.47f,white);
            Arc(441*s,0,238,3,.38f,navy,(s>0?1:0)*MathF.PI-MathF.PI/2,MathF.PI);
            foreach(int k in new[]{-1,1})
            {
                Stripe(390*s,72*k,228,3,.4f,white);
                Stripe(472*s,236*k,63,3,.4f,navy);
                for(int n=0;n<4;n++) Stripe(s*(321+n*36),78*k,n==3?12:3,11,.48f,white);
            }

            // Padded end walls, double doors, high windows and varsity pennants.
            Box(566*s,0,185,12,872,370,0xe9e3ce);
            Box(0,430*s,185,1120,12,370,0xe9e3ce);
            Box(555*s,0,122,10,850,17,navy);
            Box(0,420*s,122,1120,10,17,navy);
            Box(555*s,0,138,10,850,6,red);
            Box(0,420*s,138,1120,10,6,red);
            for(int j=-7;j<=7;j++) Box(555*s,j*29,50,12,28,99,paint);
            for(int j=-5;j<=5;j++)
            {
                Box(j*97,421*s,276,88,10,77,steel);
                for(int k=-1;k<=1;k++) Box(j*97+k*28,414*s,276,25,5,69,0xb6eaff);
                Box(j*97,409*s,276,86,4,4,white);
            }
            foreach(int k in new[]{-1,1})
            {
                Box(555*s,272*k,50,12,87,100,navy);
                foreach(int d in new[]{-1,1})
                {
                    Box(547*s,272*k+d*20,48,6,38,95,0x527088);
                    Box(543*s,272*k+d*20,70,3,21,32,0xc0e8ed);
                    Box(541*s,272*k+d*20,41,4,32,3,white);
                }
                Box(549*s,272*k,108,5,32,11,0x16936e);
                for(int n=0;n<3;n++)
                {
                    int y=k*(181+n*68), c=n==1?navy:red;
                    Box(550*s,y,248,4,48,99,c);
                    Box(547*s,y,284,3,48,6,gold);
                    Box(547*s,y,210,3,48,4,gold);
                    for(int j=0;j<5;j++)
                    {
                        float a=j*MathF.Tau/5;
                        Rod(P(545*s,y,250),P(545*s,y+MathF.Sin(a)*16,250+MathF.Cos(a)*16),5,white);
                    }
                }
                // Bleacher banks with a center aisle and guard rails.
                for(int n=0;n<5;n++)
                {
                    Box(245*k,s*(336+19*n),7+n*14,432,19,14,0x94512f);
                    Box(245*k,s*(336+19*n),15+n*14,432,21,3,0xe3984b);
                    Box(245*k,s*(325+19*n),10+n*14,428,2,6,n%2==0?paint:navy);
                    Box(0,s*(336+19*n),7+n*7,58,19,14+n*14,steel);
                }
                foreach(int x in new[]{32,456})
                {
                    Rod(P(x*k,327*s,48),P(x*k,414*s,110),3,steel);
                    for(int j=0;j<3;j++) Rod(P(x*k,(327+42*j)*s,14+28*j),P(x*k,(327+42*j)*s,48+30*j),3,steel);
                }
            }

            // Suspended backboard, painted shooter's square, rim and tapered net.
            for(int k=-1;k<=1;k+=2)
            {
                Rod(P(480*s,k*23,151),P(526*s,k*23,345),5,steel);
                Rod(P(464*s,k*23,135),P(556*s,k*23,194),4,navy);
            }
            Box(462*s,0,143,5,78,50,navy);
            Box(459*s,0,144,3,74,45,white);
            Box(457*s,0,133,2,28,22,red);
            Box(455*s,0,133,2,23,17,white);
            Box(451*s,0,120,14,6,3,0xff4815);
            Arc(441*s,0,11,2,120,0xff4915);
            for(int j=0;j<14;j++)
            {
                float a=j*MathF.Tau/14;
                foreach(float d in new[]{-.54f,.54f})
                    Rod(P(441*s,0,120)+Rad(a)*10,P(441*s,0,102)+Rad(a+d)*6,.62f,white);
            }
            // Digital clock housing above the hoop.
            Box(548*s,0,242,14,210,95,navy);
            Box(539*s,0,242,6,199,83,0x080f20);
            Box(534*s,0,279,3,190,4,gold);
            Box(534*s,0,205,3,190,4,gold);
        }
        Box(0,0,366,1140,870,12,0xb6c1ca);
        for(int x=-480;x<=480;x+=120)
        {
            Box(x,0,330,7,850,8,navy);
            Box(x,0,355,6,850,6,steel);
            for(int j=0;j<14;j++) Rod(P(x,-420+60*j,j%2==0?330:355),P(x,-360+60*j,j%2==0?355:330),3,steel);
            for(int j=-1;j<=1;j++)
            {
                Box(x,j*238,320,26,125,8,steel);
                // Pure white selects the emissive surface in gymnasium.shader.
                for(int tube=-1;tube<=1;tube++)
                    Box(x+tube*7,j*238,314,5.5f,119,5,0xffffff);
            }
        }
    }
}
