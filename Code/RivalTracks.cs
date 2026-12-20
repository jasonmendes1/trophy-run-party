using static System.MathF;
internal sealed partial class CoveMesh
{
    // Convert game-space track samples to the mesh's local horizontal axes.
    static Vector3 Local(Vector3 p)=>new(-p.y,p.x,p.z);
    void Route(RivalMode mode)
    {
        bool flight=mode==RivalMode.Gates;
        float length=RivalGame.Finish;
        Beam(-Y*4400-Z*109,Y*13300-Z*109,15400,16,0x148fc3);
        Vector3 At(float d,float lane)=>Local(RivalGame.Road(mode,d,lane));
        for(int i=0;i<720;i++)
        {
            var p=X*R(-3270,3270)+Y*R(-800,11100)-Z*99;
            Beam(p,p+X*R(12,134),R(3,19),2,0x55d5ea);
        }
        for(int j=-15;j<257;j++)
        {
            float a=j*40,b=a+40;
            if(!flight && RivalGame.Gap(a+20)) continue;
            bool fork=RivalGame.Fork(a+20);
            void Strip(float right,float left,float height,int color)
            {
                var h=Z*height;
                Quad(At(a,right)+h,At(b,right)+h,At(b,left)+h,At(a,left)+h,color);
            }
            if(!flight)
            {
                int color=(j%2==0?0xd28348:0xf2ab61);
                if(fork)
                {
                    Strip(-347,-57,0,color);
                    Strip(57,347,0,0xffc46f);
                    Strip(-70,-57,2,Gold);Strip(57,70,2,Gold);
                }
                else Strip(-347,347,0,color);
                if(j is 0 or 1 or 239 or 240)
                    for(int i=-8;i<8;i++) Strip(41*i,41*i+41,3,(i+j)%2==0?Cream:Dark);
            }
            foreach(int s in new[]{-1,1})
            {
                float edge=s*332;
                if(!flight)
                {
                    Beam(At(a,edge),At(b,edge),24,19,j%4<2?Cream:Red);
                    if(j%4==0)
                    {
                        var pillar=At(a,edge);
                        Cone(pillar.WithZ(-103),23,17,121+pillar.z,Wood);
                        Cone(pillar+Z*17,18,18,8,Gold);
                    }
                }
                if(j%11!=0)continue;
                var island=At(a,s*R(615,770)).WithZ(-100);
                Island(island.x,island.y,159,153,16,Sand);
                Palm(island.x,island.y,16,R(137,317));
                if(flight)
                {
                    Cone(island,117,43,398,0x187687,9);
                    for(int k=-2;k<=2;k++)
                    {
                        var q=island+Z*362+Y*k*38;
                        float h=R(85,266);
                        Cone(q,18,12,h,0x2cafbd);
                        Cone(q+Z*h,48,13,39,k%2==0?0xec4e94:0x4ff8e1);
                    }
                }
            }
        }
        var finish=At(length,0);
        float high=flight?608:234;
        foreach(int s in new[]{-1,1}) Cone(At(length,s*332),16,12,high,Gold);
        for(int i=-8;i<8;i++) Beam(At(length,i*41)+Z*high,At(length,(i+1)*41)+Z*high,23,48,i%2==0?Dark:Cream);
    }

    void Hurdle()
    {
        for(int j=-8;j<8;j++)
        {
            var p=X*j*40+Z*32;
            Beam(p,p+40*X,20,26,j%2==0?Red:Cream);
        }
        foreach(int side in new[]{-1,1}) Cone(X*side*295,14,10,52,Dark);
    }

    void SpeedGate()
    {
        Vector3 Ring(int i)=>X*Cos(i*Tau/32)*126+Z*Sin(i*Tau/32)*126;
        for(int i=0;i<32;i++)
        {
            Beam(Ring(i),Ring(i+1),17,17,i%4==0?Gold:0x32ffdf);
            if(i%8==0) Beam(Ring(i)*1.12f,Ring(i)*1.35f,12,12,Cream);
        }
    }
}
