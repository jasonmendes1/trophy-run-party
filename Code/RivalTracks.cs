internal sealed partial class CoveMesh
{
    // Local Y runs down the pier. Axis() maps it to world X.
    void Racetrack()
    {
        Beam(-Y*3200-Z*84,Y*13400-Z*84,16000,16,0x108ac4);
        for(int i=0;i<910;i++)
        {
            var p=X*R(-2700,2700)+Y*R(-900,11800)-Z*74;
            Beam(p,p+X*R(22,144),R(2,8),2,i%4==0?Cream:0x50cde3);
        }
        for(int j=-9;j<173;j++)
        {
            var mid=Y*(j*60)-Z*13;
            Beam(mid-X*345,mid+X*345,58,26,j%2==0?0xc7773c:0xe69751);
            foreach(int side in new[]{-1,1})
            {
                var edge=mid+X*side*334;
                Beam(edge-Y*30+Z*17,edge+Y*30+Z*17,21,10,j%4<2?Cream:Red);
                if(j%6==0)
                {
                    Cone(edge-Z*72,15,14,140,Wood);
                    Cone(edge+Z*58,17,17,10,Gold);
                }
                if(j%15==0)
                {
                    float x=side*R(670,1080);
                    Island(x,j*60,218,162,9,Sand);
                    Palm(x,j*60,9,R(180,304));
                    Rock(new Vector3(x-side*137,j*60+38,3),64,Stone);
                }
            }
            if(j%3==0)
                for(int s=-1;s<=1;s++)
                    Beam(mid+X*s*160+Z*14,mid+X*s*160+Z*14+Y*72,6,2,Cream);
        }
    }

    void FinishLines()
    {
        for(int line=0;line<2;line++)
        {
            var pos=Y*(line*RivalGame.Finish);
            for(int i=-8;i<8;i++)
                for(int k=0;k<2;k++)
                {
                    var p=pos+X*(41*i)+Y*(41*k)+Z*3;
                    Beam(p,p+X*41,41,3,(i+k)%2==0?Dark:Cream);
                }
        }
        var end=Y*RivalGame.Finish;
        foreach(int side in new[]{-1,1}) Cone(end+X*324*side,16,12,249,Gold);
        for(int i=-8;i<8;i++)
        {
            var p=end+X*40*i+Z*227;
            Beam(p,p+40*X,14,48,i%2==0?Red:Cream);
        }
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
        foreach(int side in new[]{-1,1})
        {
            var post=X*side*96;
            Cone(post,12,7,118,0x114572);
            Cone(post+Z*103,14,14,19,0x43ffe1);
            Tri(post+Z*92,post+Z*54,post-X*side*34+Z*73,Gold);
            for(int j=0;j<3;j++)
            {
                var p=Z*4+Y*(30*j-32);
                Beam(p-X*side*65,p+Y*24,12,3,0x54ffcc);
            }
        }
    }
}
