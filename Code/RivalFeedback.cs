using System;
using static System.MathF;

public sealed partial class BoardView
{
    void ShowLarva(PartyPlayerState carrier)
    {
        if(match.Phase==TurnPhase.MatchEnded)return;
        float time=Time.Now;
        bool loose=carrier==null;
        bool lethal=match.RelayDeadline>0 && match.RelayDeadline<=time;
        var up=Vector3.Up;
        var dir=loose?match.LarvaDirection:carrier.Facing;
        if(dir.Length<.01f)dir=Vector3.Forward;
        var side=Vector3.Cross(up,dir);
        var origin=loose?match.Objective+up*19:
            carrier.ArenaPosition+up*(85+carrier.JumpHeight)-dir*10;
        if(loose)
        {
            float t=Math.Clamp((time-match.ThrownAt)/.42f,0,1);
            origin+=up*(65*(1-t));
            var prey=match.Combatants.FirstOrDefault(q=>q.Seat==match.HuntedSeat);
            if(prey!=null)
            {
                var point=prey.ArenaPosition+up*(prey.JumpHeight+112+Sin(time*7)*6);
                foreach(int s in new[]{-1,1})
                    Block(point+new Vector3(0,9*s,0),new Vector3(8,30,7),new Color(2,.18f,.05f),Rotation.FromRoll(s*42));
            }
        }
        float wave=time*(loose?19:10);
        var body=lethal?new Color(2,.28f,.09f):new Color(.83f,1.4f,.24f);
        for(int i=6;i>=0;i--)
        {
            float width=37-i*2.7f+Sin(wave-i)*2;
            var center=origin-dir*(i*(10+Sin(wave)*1.6f))+side*Sin(i*.86f-wave)*i*1.6f+up*(3+Sin(wave-i)*3);
            Disc(center,width,i%2==0?body:body*.78f,width);
        }
        foreach(int s in new[]{-1,1})
        {
            var eye=origin+up*16+side*9*s+dir*9;
            Disc(eye,13,Color.White,13);
            Disc(eye+up*5+dir*3,7,Color.Black,7);
            Disc(origin+dir*18+side*s*7,8,new Color(.23f,.08f,.23f),9);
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
