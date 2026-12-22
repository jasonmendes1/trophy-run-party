using System;

public sealed partial class BoardGameManager
{
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    internal void RelayBurst(Vector3 feet,float floor)
    {
        if(!Application.IsDedicatedServer) GetComponent<BoardView>()?.BeginRelayBurst(feet,floor);
    }
}

public sealed partial class BoardView
{
    Vector3 relayOrigin;
    float relayFloor;
    float relayBurstTime=-100;

    internal void BeginRelayBurst(Vector3 feet,float floor)
    {
        relayOrigin=feet+Vector3.Up*42;
        relayFloor=floor+3;
        relayBurstTime=Time.Now;
    }

    void RelayBlood()
    {
        float age=Time.Now-relayBurstTime;
        if(age<0 || age>2.6f) return;
        var dark=new Color(.32f,.004f,.012f);
        var red=new Color(1.38f,.013f,.024f);
        float fade=1-Smooth((age-1.6f)/1f);
        // Initial rupture, followed by ballistic drops that flatten into a splatter.
        if(age<.21f)
        {
            float pulse=MathF.Sin(age*MathF.PI/.21f);
            Disc(relayOrigin,94*pulse,red,72*pulse);
        }
        for(int i=0;i<48;i++)
        {
            float t=age-i%6*.012f;
            if(t<=0) continue;
            var radial=Rotation.FromYaw(i*137.51f).Forward;
            float velocity=65+i%8*39;
            float fall=(velocity+MathF.Sqrt(velocity*velocity+1840*Math.Max(0,relayOrigin.z-relayFloor)))/920;
            float flight=Math.Min(t,fall);
            var point=relayOrigin+radial*(flight*(42+i%9*27))
                +Vector3.Up*(velocity*flight-460*flight*flight);
            float width=(6+i%5*2.7f)*fade;
            var color=i%3==0 ? dark : red;
            if(t<fall)
            {
                if(i%6==0)
                    Block(point,new Vector3(width,1.4f*width,width),dark,Rotation.From(t*490,i*43,t*612));
                else Disc(point,width,color,width*1.35f);
            }
            else Disc(point.WithZ(relayFloor+.08f*(i%7)),width*1.75f,color,1.7f*fade);
        }
        float pool=Smooth((age-.18f)/.46f)*fade;
        if(pool>0) Disc(relayOrigin.WithZ(relayFloor),96*pool,dark,2);
    }
}
