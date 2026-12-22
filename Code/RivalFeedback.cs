using System;
using static System.MathF;

public sealed partial class BoardView
{
    readonly Vector3[] relaySpine=new Vector3[8];
    float spineLaunch=-1;

    void ShowLarva(PartyPlayerState carrier)
    {
        if(match.Phase==TurnPhase.MatchEnded)return;
        float time=Time.Now;
        bool loose=carrier==null;
        float remaining=match.RelayDeadline>0?match.RelayDeadline-time:RivalGame.LarvaLifetime;
        float warning=Smooth((12-remaining)/8);
        float danger=Smooth((5-remaining)/5);
        var up=Vector3.Up;
        var dir=loose?match.LarvaDirection:carrier.Facing;
        if(dir.Length<.01f)dir=Vector3.Forward;
        var side=Vector3.Cross(up,dir);
        // Lime fades to amber, then orange. Reserve pure red for lethal contact.
        var body=new Color(.55f+1.35f*warning,1.4f-.55f*warning-.56f*danger,.18f-.15f*warning);
        if(remaining<=0)body=new Color(2,.025f,.04f);
        body*=1+danger*.23f*Sin(time*17);
        Vector3 origin;
        if(loose)
        {
            float t=match.ThrownAt>0?Math.Clamp((time-match.ThrownAt)/RivalGame.LaunchTime,0,1):1;
            var ground=match.Objective.WithZ(0);
            origin=ground+up*(19+65*(1-t)+32*Sin(t*PI));
            var prey=match.Combatants.FirstOrDefault(q=>q.Seat==match.HuntedSeat);
            if(prey!=null)
            {
                var point=prey.ArenaPosition+up*(112+Sin(time*7)*6);
                for(int s=-1;s<=1;s+=2)
                    Block(point+new Vector3(0,9*s,0),new Vector3(8,30,7),new Color(2,.18f,.05f),Rotation.FromRoll(s*42));
            }
            // Each link follows the previous one, folding in at a corner if network
            // snapshots skipped the turn. Never project a straight tail through stone.
            bool reset=spineLaunch!=match.ThrownAt || (relaySpine[0]-ground).Length>130;
            spineLaunch=match.ThrownAt;
            relaySpine[0]=ground;
            for(int i=1;i<relaySpine.Length;i++)
            {
                var prev=relaySpine[i-1];
                var delta=reset?-dir*10:relaySpine[i]-prev;
                var link=prev+(delta.Length>10?delta.Normal*10:delta);
                relaySpine[i]=LarvaRoutes.Clear(prev,link)?link:prev;
                float width=34-i*2.7f;
                var ripple=side*Sin(i-time*19)*3+up*Sin(time*19-i)*3;
                Disc(relaySpine[i]+up*origin.z+ripple,width,i%2==0?body:body*.76f,width);
            }
        }
        else
        {
            spineLaunch=-1;
            float age=match.Constricting?time-match.SqueezeStart:0;
            float wrap=Smooth(age/.58f),tight=Smooth(age/RivalGame.SqueezeTime);
            float pulse=Sin(time*24);
            var basePos=carrier.ArenaPosition;
            origin=basePos+up*(87-17*wrap+4*tight)+dir*(9+4*wrap);
            for(int i=1;i<=26;i++)
            {
                float u=i/26f;
                float angle=u*(270+450*wrap)+wrap*360;
                float radius=13+wrap*10-tight*8+1.5f*Sin(time*10-u*8);
                var center=basePos+Rotation.FromYaw(angle)*dir*radius
                    +up*(84-u*(13+34*wrap)+4*Sin(time*10-u*9));
                float size=18-6*u+wrap*(3+pulse);
                Disc(center,size,i%4<2?body:body*.68f,size);
            }
        }
        Disc(origin,37,body,37);
        for(int s=-1;s<=1;s+=2)
        {
            var eye=origin+up*16+side*9*s+dir*9;
            Disc(eye,13,Color.White,13);
            Disc(eye+up*5+dir*3,7,Color.Black,7);
            Disc(origin+dir*16+side*s*7,8,new Color(.23f,.08f,.23f),9);
        }
    }

    void PearlBlast(PartyPlayerState p)
    {
        float t=Math.Clamp(1-(p.StunnedUntil-Time.Now),0,1);
        var up=Vector3.Up;
        var origin=p.ArenaPosition-Vector3.Forward*30+up*32;
        if(t<.26f)
        {
            float size=138*Sin((t+.03f)*PI/.3f);
            Disc(origin,size,new Color(2,.38f,.06f),size);
            Disc(origin+up*23,size*.84f,new Color(2,1.68f,.27f),size*.86f);
        }
        if(t<.65f)
        {
            float u=t/.65f;
            for(int i=0;i<16;i++)
            {
                var d=Rotation.FromYaw(137.5f*i)*Vector3.Forward;
                var pos=origin+d*u*(100+i%4*21)+up*u*(244+i%3*40-u*284);
                float size=(1-u)*(i%2==0?24:12);
                Disc(pos,size,i%2==0?new Color(2,.47f,.03f):Color.Yellow,size);
            }
        }
        for(int i=0;i<6;i++)
        {
            var d=Rotation.FromYaw(i*60+32*t)*Vector3.Forward;
            float size=52*Sin(PI*t);
            Disc(origin+d*(20+49*t)+up*(16+89*t),size,new Color(.27f,.24f,.31f),size);
        }
        for(int i=0;i<3;i++)
        {
            var point=p.ArenaPosition+up*108+Rotation.FromYaw(i*120+490*t)*Vector3.Forward*36;
            Block(point,new Vector3(15,15,12),Color.Yellow,Rotation.From(45,360*t,45));
        }
    }
}
