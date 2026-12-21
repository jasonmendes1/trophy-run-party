using System;

public sealed partial class BoardView
{
    readonly List<BoardTile> cupPath=new();
    int guideStart=-1, guideGoal=-1;
    SpotLight lantern;

    void DrawCupChest()
    {
        if(match.Altar<0 || match.Phase is TurnPhase.WaitingForPlayers or TurnPhase.TrophyReward
            || match.ChallengeVisible || match.Ceremony) return;
        var at=match.Tiles[match.Altar].WorldPosition;
        if(match.Phase==TurnPhase.HighTide) at=TidePosition()-Vector3.Up*108;
        if(match.Players.Any(p=>p.CurrentTileIndex==match.Altar))
            at+=Vector3.Forward*72;
        PlaceWorld(Asset(CoveMesh.Layer.CupChest),at+Vector3.Up*8,Color.White,Vector3.One);
    }
    bool tideLanded;

    // Each forward edge costs one die pip. Rebuild only after a step or a Cup move.
    void FindCupPath(int start,int goal)
    {
        guideStart=start;
        guideGoal=goal;
        cupPath.Clear();
        var parent=new Dictionary<int,int> { [start]=-1 };
        var pending=new Queue<int>();
        pending.Enqueue(start);
        while(pending.Count>0)
        {
            int current=pending.Dequeue();
            foreach(var next in match.Tiles[current].NextTiles)
            {
                // Starting on the Cup still requires a full lap to visit it again.
                if(next.TileId==goal)
                {
                    cupPath.Add(next);
                    for(int i=current;i>=0;i=parent[i]) cupPath.Add(match.Tiles[i]);
                    cupPath.Reverse();
                    return;
                }
                if(parent.TryAdd(next.TileId,current)) pending.Enqueue(next.TileId);
            }
        }
    }

    void DrawCupGuide()
    {
        if(lantern!=null) lantern.Enabled=false;
        if(match.Aiming || match.Altar<0 || !match.MyTurn ||
            match.Phase is not (TurnPhase.PlayerTurnIntro or TurnPhase.WaitingForRoll or
                TurnPhase.Rolling or TurnPhase.Moving or TurnPhase.ChoosingBranch)) return;
        int start=match.CurrentPlayer.CurrentTileIndex;
        if(match.Phase==TurnPhase.Moving) start=match.Destination;
        if(start==match.Altar && match.Phase==TurnPhase.Moving) return;
        if(start!=guideStart || match.Altar!=guideGoal) FindCupPath(start,match.Altar);
        if(cupPath.Count<2) return;

        lantern??=Visual("Cup guide").AddComponent<SpotLight>();
        lantern.Enabled=true;
        lantern.Shadows=false;
        lantern.Radius=150;
        lantern.ConeInner=12;
        lantern.ConeOuter=28;
        lantern.WorldRotation=Rotation.FromPitch(90);
        float progress=Time.Now*1.35f%1;
        float size=FreePan ? 26 : 12;
        for(int i=1;i<cupPath.Count;i++)
        {
            var a=cupPath[i-1].WorldPosition;
            var b=cupPath[i].WorldPosition;
            // Leave the space icons clear, including in the full map view.
            for(int j=0;j<3;j++)
            {
                float fraction=.31f+.19f*j;
                float pulse=Math.Max(0,1-MathF.Abs(progress-fraction)*4);
                PlaceWorld(board.Pad,Vector3.Lerp(a,b,fraction)+Vector3.Up*25,
                    new Color(.06f+pulse,2.4f,3.8f),Vector3.One*(size*(1+.5f*pulse))/board.Pad.Bounds.Size);
            }
        }
        var light=Vector3.Lerp(cupPath[0].WorldPosition,cupPath[1].WorldPosition,.18f+.65f*progress);
        lantern.WorldPosition=light+Vector3.Up*96;
        PlaceWorld(board.Pad,light+Vector3.Up*(36+6*MathF.Sin(progress*MathF.PI)),
            new Color(4,3,.25f),Vector3.One*(size*1.6f)/board.Pad.Bounds.Size);
    }

    Vector3 TidePosition()
    {
        float age=match.Elapsed;
        var from=match.Tiles[match.PreviousAltar].WorldPosition;
        var to=match.Tiles[match.Altar].WorldPosition;
        float fall=Math.Clamp((age-2.5f)/(BoardGameManager.CupLanding-2.5f),0,1);
        float lift=Smooth((age-.65f)/.65f)*(1-fall*fall);
        return Vector3.Lerp(from,to,Smooth((age-1.3f)/1.08f))+Vector3.Up*(108+355*lift);
    }

    void FrameTide(ref Vector3 target,ref float zoom)
    {
        float age=match.Elapsed;
        var cup=TidePosition();
        float wide=Smooth((age-.8f)/.48f)*(1-Smooth((age-2.28f)/.5f));
        target=cup-Vector3.Up*(45+95*wide);
        zoom=680+920*wide;
    }

    void ShowTide()
    {
        float age=match.Elapsed;
        float impact=age-BoardGameManager.CupLanding;
        float bounce=impact>0 ? MathF.Abs(MathF.Sin(impact*13))*MathF.Exp(-impact*6)*65 : 0;
        trophy.WorldPosition=TidePosition()+Vector3.Up*bounce;
        trophy.WorldRotation*=Rotation.FromYaw(360*Smooth((age-.7f)/1.8f));
        if(impact<0 || tideLanded) return;
        tideLanded=true;
        Blast(trophy.WorldPosition-Vector3.Up*32);
    }
}
