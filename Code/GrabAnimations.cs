using System;

public sealed partial class BoardView
{
    sealed class GrabLane
    {
        public int Answer, Points, Delta, Direction;
        public float Start=-10;
        public readonly List<ModelRenderer> Rays=new();
        public TextRenderer Score;

        public void Destroy()
        {
            Score?.GameObject.Destroy();
            foreach(var ray in Rays) ray.GameObject.Destroy();
        }
    }

    readonly Dictionary<int,GrabLane> grabLanes=new();

    void UpdateGrabLanes()
    {
        bool active=(match.Phase is TurnPhase.ActiveMatch or TurnPhase.MatchEnded)
            && (!match.ActionMode || match.Challenge.GameMode is CoinRain);
        if(!active && grabLanes.Count==0) return;
        foreach(var p in match.Seats)
        {
            if(!active || !p.Occupied)
            {
                if(grabLanes.Remove(p.Seat,out var old)) old.Destroy();
                continue;
            }
            if(!grabLanes.TryGetValue(p.Seat,out var lane))
                grabLanes.Add(p.Seat,lane=new GrabLane());
            if(match.ActionMode ? lane.Points==p.Points : lane.Answer==p.AnsweredBeat || p.AnsweredBeat==0) continue;
            lane.Start=Time.Now;
            lane.Answer=p.AnsweredBeat;
            lane.Delta=match.ActionMode ? p.Points-lane.Points : p.LastDelta;
            lane.Direction=match.Challenge.GameMode is SignalRush ? p.LastAnswer switch { 0=>1, 1=>-1, _=>0 } : -1;
            lane.Points=p.Points;
            if(lane.Score==null)
            {
                lane.Score=Visual("Score pop").AddComponent<TextRenderer>();
                lane.Score.FontSize=64;
                lane.Score.FontWeight=900;
                for(int i=0;i<8;i++) lane.Rays.Add(Prop("Catch spark",board.Pad));
            }
            lane.Score.Text=lane.Delta>=0 ? $"+{lane.Delta}" : lane.Delta.ToString();
            lane.Score.Color=lane.Delta==0 ? Color.White : lane.Delta>0 ? new Color(2,1.65f,.14f) : new Color(2,.075f,.045f);
        }
    }

    float AnimateGrab(GrabLane lane, PartyPlayerState p, SkinnedModelRenderer pawn, Vector3 pos)
    {
        float age=Time.Now-lane.Start;
        bool rain=match.ActionMode;
        bool good=lane.Delta>=0;
        var side=new Vector3(0,lane.Direction,0);
        var contact=pos+side*42+Vector3.Up*95;
        if(lane.Score==null) return 0;
        float impact=age-(rain ? 0 : .14f);
        if(!rain && age<.65f)
        {
            float reach=MathF.Sin(MathF.PI*Math.Clamp(age/.28f,0,1));
            float kick=MathF.Sin(MathF.PI*Math.Clamp(impact/.37f,0,1));
            float settle=MathF.Sin(MathF.PI*Math.Clamp((impact-.37f)/.14f,0,1));
            float lean=lane.Direction*(reach*21+(good ? -9 : -42)*kick);
            float nod=lane.Direction==0 ? (p.LastAnswer==2 ? -24 : 32)*reach : 0;
            pawn.WorldRotation=Rotation.From(-26+nod+(good ? 4 : -29)*kick,180,lean);
            float stretch=(lane.Direction==0 && p.LastAnswer==3 ? -.25f : .12f)*reach-.17f*settle;
            pawn.WorldScale*=new Vector3(1-stretch*.5f,1-stretch*.5f,1+stretch);
        }
        float t=Math.Clamp(impact/.86f,0,1);
        var view=Rotation.From(rain ? 64 : 40,0,0);
        if(rain) contact=pos+Vector3.Up*(p.JumpHeight+62);
        var label=lane.Score;
        label.Enabled=impact>=0 && t<1;
        if(label.Enabled)
        {
            label.WorldRotation=view;
            float offset=rain ? 32 : match.Challenge.GameMode is SignalRush ? -32 : 4;
            label.WorldPosition=contact+view.Up*(23+53*t*(2-t))+side*offset-view.Forward*34;
            label.Scale=(.8f+.3f*MathF.Sin(MathF.PI*Math.Clamp(t*4,0,1)))*Math.Clamp((1-t)*5,0,1);
        }
        for(int i=0;i<lane.Rays.Count;i++)
        {
            var ray=lane.Rays[i];
            ray.Enabled=impact>=0 && impact<.39f;
            if(!ray.Enabled) continue;
            float u=impact/.39f;
            var turn=view*Rotation.FromRoll(45*i+u*24);
            ray.WorldRotation=turn;
            ray.WorldPosition=contact+turn.Up*(12+u*(i%2==0?62:42))-Vector3.Up*23*u*u;
            ray.WorldScale=new Vector3(5,5,21)*(1-u)/64;
            ray.Tint=i%2==0 ? label.Color : good ? Color.White : new Color(2,.4f,.02f);
        }
        return rain ? 0 : (good ? 52 : 25)*MathF.Sin(MathF.PI*Math.Clamp(age/.51f,0,1));
    }
}
