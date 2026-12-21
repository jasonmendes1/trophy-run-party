using System;

public sealed partial class BoardView
{
    readonly List<ModelRenderer> confetti=new();
    readonly List<SpotLight> lights=new();
    readonly Dictionary<int,ModelRenderer> medals=new();
    bool OnPodium => match.Ceremony || match.Phase==TurnPhase.ResultsScreen;

    bool IsChampion(PartyPlayerState p) => match.Phase switch {
        TurnPhase.Finished => match.Rank(p)==1,
        TurnPhase.Bonus => match.WonBonus(p),
        TurnPhase.ResultsScreen => p.Placement==1 && p.Prize>0,
        _ => false
    };

    // Rise in reverse order. Tied players share the same height and reveal beat.
    Vector3 Stage(PartyPlayerState p,ModelRenderer stand,SkinnedModelRenderer pawn)
    {
        bool bonus=match.Phase==TurnPhase.Bonus;
        bool final=match.Phase==TurnPhase.Finished;
        bool winner=IsChampion(p);
        int n=match.Players.Count();
        int i=final ? match.Standings.TakeWhile(x=>x!=p).Count() :
            bonus ? match.Players.Count(x=>x.Seat<p.Seat) :
            match.Players.Count(x=>x.Placement<p.Placement || (x.Placement==p.Placement && x.Seat<p.Seat));
        int rank=final ? match.Rank(p) : winner ? 1 : bonus || p.Prize==0 ? 0 : p.Placement;
        float x=bonus ? ((n-1)*.5f-i)*125 : i==0 ? 0 : (i%2==1?1:-1)*((i+1)/2)*125;
        if(!bonus && n%2==0) x-=62.5f;
        float age=Math.Max(0,match.Elapsed);
        float start=rank switch { 1=>.9f, 2=>.58f, 3=>.29f, _=>0 };
        float rise=Math.Clamp((age-start)/.45f,0,1)-1;
        float height=rank switch { 1=>bonus?74:105, 2=>68, 3=>40, _=>12 };
        float h=6+(height-6)*(1+rise*rise*(2.5f*rise+1.5f));
        var floor=ArenaCenter+new Vector3(x,0,0);
        stand.Model=board.Deck;
        stand.WorldScale=new Vector3(115,108,h)/board.Deck.Bounds.Size;
        stand.WorldPosition=floor+Vector3.Up*(h*.5f)-stand.Model.Bounds.Center*stand.WorldScale;
        stand.Tint=rank switch { 1=>new Color(1,.65f,.04f),2=>new Color(.72f,.86f,1),3=>new Color(.83f,.34f,.13f),_=>new Color(.19f,.24f,.32f) };
        if(rank is >=1 and <=3)
        {
            while(lights.Count<=i)
            {
                var light=Visual("Winner spotlight").AddComponent<SpotLight>();
                light.Radius=620;
                light.ConeInner=7;
                light.ConeOuter=13;
                light.Shadows=false;
                light.WorldRotation=Rotation.From(72,-90,0);
                lights.Add(light);
            }
            lights[i].Enabled=age>=start;
            lights[i].WorldPosition=floor+new Vector3(0,115,475);
        }

        // Wind up, leap with the arm swing, then settle into a smaller encore.
        float beat=Math.Max(0,age-1.22f)%2.4f;
        float u=Math.Clamp(beat/.58f,0,1);
        float hop=winner ? 4*u*(1-u)*(age<2?43:24) : 0;
        float turn=winner && age<2 ? 360*u*u*(3-2*u) : 0;
        float rock=MathF.Sin(age*5+i)*(winner ? 7 : 2);
        pawn.WorldRotation=Rotation.From(-12,90+turn+(winner ? 0 : Math.Clamp(x*.045f,-18,18)),rock);
        return floor+Vector3.Up*(h+hop);
    }

    void ShowFinale()
    {
        int showing=0;
        bool results=match.Phase==TurnPhase.ResultsScreen;
        bool final=match.Phase==TurnPhase.Finished;
        float age=Math.Max(0,match.Elapsed);
        int count=OnPodium ? match.Players.Count() : 0;
        bool celebrate=false;
        if(OnPodium)
        {
            arena.Enabled=true;
            float pullback=MathF.Exp(-age*3);
            ViewCamera.WorldRotation=Rotation.From(15+10*pullback,-90,0);
            float range=Math.Max(670,count*(results?172:114))*(1+.18f*pullback);
            // Leave room on the left for the results panel.
            var aim=ArenaCenter+new Vector3(results ? .24f*range : 0,0,156);
            ViewCamera.WorldPosition=aim-ViewCamera.WorldRotation.Forward*range;
            foreach(var p in match.Players)
            {
                if(!IsChampion(p)) continue;
                celebrate=true;
                if(age<1.17f) continue;
                var model=results ? Asset(CoveMesh.Layer.GoldCoin) : trophy.Model;
                if(!medals.TryGetValue(p.Seat,out var medal))
                    medals.Add(p.Seat,medal=Prop("Victory prize",model));
                if(medal.Model!=model) medal.Model=model;
                showing|=1<<p.Seat;
                medal.Enabled=true;
                float t=age-1.17f;
                float pop=Math.Clamp(t/.38f,0,1);
                float size=pop+.34f*MathF.Sin(pop*MathF.PI);
                medal.WorldScale=(results ? Vector3.One*1.35f : Vector3.One*TrophyScale)*Math.Max(.001f,size);
                medal.WorldRotation=Rotation.FromYaw(360*pop+28*MathF.Sin(t*3))
                    *(results ? Rotation.From(90,90,0) : Rotation.FromYaw(90));
                var stand=bases[p.Seat];
                var center=stand.WorldPosition+stand.WorldScale*board.Deck.Bounds.Center.WithZ(board.Deck.Bounds.Maxs.z);
                medal.WorldPosition=center+Vector3.Up*(135+34*pop+7*MathF.Sin(t*4))
                    -(results ? Vector3.Zero : medal.WorldRotation*(model.Bounds.Center*medal.WorldScale));
            }
        }
        foreach(var pair in medals)
            if((showing & (1<<pair.Key))==0) pair.Value.Enabled=false;
        if(celebrate) EnsureConfetti();
        for(int i=0;i<confetti.Count;i++)
        {
            var f=confetti[i];
            float t=age-.69f-i%13*.028f;
            if((final || match.Phase==TurnPhase.ResultsScreen) && t>0) t%=3.4f;
            f.Enabled=celebrate && t>=0 && t<2.1f;
            if(!f.Enabled) continue;
            float side=i%2==0?1:-1;
            float width=Math.Max(210,count*62);
            float x=side*width*(1-t*(i*73%109)*.012f)+18*MathF.Sin(t*8+i);
            float z=24+t*(490+i*47%225)-355*t*t;
            f.WorldPosition=ArenaCenter+new Vector3(x,i*71%240-165,z);
            f.WorldRotation=Rotation.From(t*690+i,t*411,t*1030);
        }
    }

    void EnsureConfetti()
    {
        if(confetti.Count==0)
            for(int i=0;i<128;i++)
            {
                var fleck=Prop("Confetti",board.Deck);
                fleck.Tint=BoardGameManager.Palette[i%8];
                fleck.WorldScale=new Vector3(8,4,1)/board.Deck.Bounds.Size;
                confetti.Add(fleck);
            }
    }
}
