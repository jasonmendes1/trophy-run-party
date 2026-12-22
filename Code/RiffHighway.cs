using Sandbox.UI;
using System;

public sealed class RiffHighway : Panel
{
    [Parameter] public BoardGameManager Match {get;set;}
    static readonly Color[] Colors={
        new(.23f,1,.53f), new(1,.22f,.33f), new(1,.87f,.21f),
        new(.19f,.65f,1), new(1,.49f,.12f)
    };
    static readonly Color Ink=new(.035f,.04f,.105f);
    static readonly Color Mint=new(.38f,1,.91f);
    public override void OnDraw(Painter paint)
    {
        if(Match?.Phase!=TurnPhase.ActiveMatch) return;
        float w=paint.Bounds.Width,h=paint.Bounds.Height;
        var players=Match.Players.ToArray();
        if(players.Length==0) return;
        float width=Math.Min(w/players.Length,h*.79f);
        float start=(w-width*players.Length)/2;
        paint.Fill=Ink.WithAlpha(.52f);
        paint.Rect(new Rect(0,h*.14f,w,h*.86f));
        for(int i=0;i<players.Length;i++)
            Track(paint,players[i],start+width*(i+.5f),width,h,Match.Elapsed);
    }

    void Track(Painter paint,PartyPlayerState player,float center,float width,float height,float now)
    {
        bool local=player==Match.LocalPlayer;
        var state=player.Riff;
        float unit=Math.Min(width/480,height/920);
        float top=height*.32f, target=height*.84f, depth=target-top;
        float Size(float y)=>width*(.42f+.46f*(y-top)/depth);
        float X(float lane,float y)=>center+(lane-2)*Size(y)/5;
        float Y(float time)
        {
            float t=(time-now)/2;
            return top+depth*(1-t)/(1+.85f*t);
        }
        void Strip(Painter p,float lane,float a,float b,float thickness,Color color)
        {
            p.Fill=color;
            p.Quad(new(X(lane-thickness,a),a),new(X(lane+thickness,a),a),
                new(X(lane+thickness,b),b),new(X(lane-thickness,b),b));
        }
        void Box(Painter p,float x,float y,float w,float h,Color color)
        {
            p.Fill=color;
            p.Rect(new Rect(x-w/2,y-h/2,w,h),h/2);
        }
        void Label(Painter p,string text,float x,float y,float size,Color color)
        {
            p.TextStyle=TextStyle.Default with {FontName="Poppins",FontWeight=800,FontSize=size*ScaleFromScreen,Color=color,Alignment=TextFlag.Center};
            p.Text(text,new Rect(x-width/2,y-size,width,size*2));
        }

        float bottom=height*.93f;
        Strip(paint,2,top,bottom,2.54f,local?Mint:Color.Gray);
        Strip(paint,2,top,bottom,2.5f,Ink);
        for(int lane=0;lane<5;lane++)
        {
            Strip(paint,lane,top,bottom,.49f,Colors[lane].WithAlpha(.075f));
            Strip(paint,lane,top,bottom,.009f,Color.White.WithAlpha(.21f));
        }
        for(int beat=(int)(now*2);beat<=now*2+4;beat++)
        {
            float y=Y(beat*.5f);
            if(y<bottom) Box(paint,center,y,Size(y),beat%4==0?4:2,Color.White.WithAlpha(beat%4==0?.48f:.19f));
        }
        Box(paint,center,target,Size(target),3,Color.White.WithAlpha(.87f));
        int keys=local?Match.LocalFrets:state.Keys;
        for(int lane=0;lane<5;lane++)
        {
            float x=X(lane,target),r=Size(target)/5;
            bool down=(keys & (1<<lane))!=0;
            var color=Colors[lane];
            if(state.Next>0 && state.Combo>0 && now-state.At<.19f &&
                (RiffTide.Notes[state.Next-1].Mask & (1<<lane))!=0)
            {
                float glow=Math.Clamp(1-(now-state.At)/.19f,0,1);
                Box(paint,x,target,r*(1.4f-.4f*glow),r*(.8f-.2f*glow),color.WithAlpha(.52f*glow));
                for(int spark=-1;spark<=1;spark++)
                    Box(paint,x+spark*r*.38f*(1-glow),target-r*(1-glow)*(spark==0?1.1f:.74f),r*.08f,r*.08f,Color.White.WithAlpha(glow));
            }
            if(down) Box(paint,x,target,r,.64f*r,color.WithAlpha(.28f));
            Box(paint,x,target,r*.88f,r*.42f,color);
            Box(paint,x,target,r*.78f,r*.32f,down?Color.White:Ink);
            Label(paint,(lane+1).ToString(),x,target+r*.42f,r*.26f,color);
        }
        var chart=RiffTide.Notes;
        for(int j=state.Next;j<chart.Length;j++)
        {
            var n=chart[j];
            if(n.Time>now+2) break;
            bool held=j==state.Next && state.Partial==n.Mask;
            float y=held?target:Math.Min(target+Size(target)*.025f,Y(Math.Max(n.Time,now-.15f)));
            if(!held && now>n.Time+.12f) continue;
            for(int lane=0;lane<5;lane++)
            {
                if((n.Mask & (1<<lane))==0) continue;
                float x=X(lane,y),r=Size(y)/5;
                var c=Colors[lane];
                if(n.Length>0)
                {
                    float end=Y(Math.Min(now+2,Math.Max(now,n.Time+n.Length)));
                    Strip(paint,lane,end,y,.105f,c);
                    Strip(paint,lane,end,y,.028f,Color.White);
                }
                Box(paint,x,y+.046f*r,.77f*r,.34f*r,Color.Black);
                Box(paint,x,y,.74f*r,.32f*r,c);
                Box(paint,x,y-.05f*r,.49f*r,.17f*r,held?Color.White:Ink.WithAlpha(.68f));
                Box(paint,x,y-.08f*r,.36f*r,.08f*r,Color.White);
            }
        }
        Box(paint,center,height*.22f,width*.91f,unit*116,Ink.WithAlpha(.94f));
        Label(paint,local?"RIFF TIDE   /   YOU":player.DisplayName,center,height*.22f-30*unit,19*unit,local?Mint:Color.White);
        Label(paint,$"{player.Points:N0}    •    {state.Combo} streak    ×{state.Multiplier}",center,height*.22f+3*unit,25*unit,Color.White);
        bool show=state.Next<chart.Length && state.Partial==chart[state.Next].Mask || now-state.At<.42f && state.At>0;
        Label(paint,show?state.Grade==RiffGrade.OffBeat?"OFF BEAT":state.Grade.ToString().ToUpperInvariant():now<2?"1  2  3  4  5":"",center,height*.22f+35*unit,21*unit,
            state.Grade is RiffGrade.Miss or RiffGrade.Dropped or RiffGrade.OffBeat?Colors[1]:Colors[2]);
        Box(paint,center,height*.96f,width*.88f,5*unit,Ink);
        float progress=width*.88f*Math.Clamp(now/35,0,1);
        Box(paint,center-width*.44f+progress/2,height*.96f,progress,5*unit,Mint);
    }
}
