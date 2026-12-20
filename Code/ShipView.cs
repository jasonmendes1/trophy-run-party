using System;
using static System.MathF;

public sealed partial class BoardView
{
    static (Vector3 Center,Rotation Tilt) ShipPose(PartyPlayerState ship)
    {
        float t=ship.Hull==0 ? Math.Clamp((Time.Now-ship.SinkStarted)/1.52f,0,1) : 0;
        var center=ship.ArenaPosition+Vector3.Up*(2+Sin(Time.Now*3+ship.Seat)*2+9*Sin(t*PI)-208*t*t);
        var tilt=Rotation.LookAt(ship.Facing)*Rotation.From(46*t,0,74*t*t);
        return (center,tilt);
    }

    void ShipView(PartyPlayerState ship)
    {
        var (pos,r)=ShipPose(ship);
        bool sinking=ship.Hull==0;
        float age=Time.Now-ship.SinkStarted;
        if(!sinking || age<1.53f)
        {
            var tint=!sinking && Time.Now<ship.ShieldUntil ? new Color(.53f,1,1.8f) : Color.White;
            Place(Asset(CoveMesh.Layer.Sloop),pos,tint,Vector3.One).WorldRotation=r;
            Block(pos+r.Backward*48+r.Left*21+r.Up*126,new Vector3(5,48,31),ship.ColorTint,r);
        }
        if(sinking)
        {
            if(age<.32f || age>2.1f)return;
            var water=ship.ArenaPosition+Vector3.Up*3;
            for(int j=0;j<28;j++)
            {
                float t=(age-.32f-(j%5)*.064f)/1.43f;
                if(t<0 || t>=1)continue;
                var dir=Rotation.FromYaw(j*137.5f)*Vector3.Forward;
                float lift=Max(0,t*(1-1.6f*t))*(450+j%4*112);
                var at=water+dir*(24+t*(93+j%5*11))+Vector3.Up*lift;
                var size=(1-t)*(15+j%3*4);
                Disc(at,size,j%3==0?Color.White:new Color(.37f,.94f,1.45f),lift>0?size*1.6f:4);
            }
            return;
        }
        if(Abs(ship.Speed)>26)
            for(int j=0;j<6;j++)
                Disc(pos+r.Backward*(72+j*12)+r.Left*(j%2==0?1:-1)*19,22-j*2,Color.White);

        var camera=ViewCamera.WorldRotation;
        var bar=ship.ArenaPosition+Vector3.Up*178-camera.Forward*26;
        Block(bar,new Vector3(5,112,19),new Color(.025f,.045f,.09f),camera);
        for(int i=0;i<RivalGame.FullHull;i++)
        {
            var color=i>=ship.Hull?new Color(.15f,.2f,.25f):ship.Hull==1?new Color(2,.16f,.08f):new Color(.12f,1.4f,.42f);
            Block(bar+camera.Right*(i-1)*35-camera.Forward*4,new Vector3(4,32,12),color,camera);
        }
    }
}
