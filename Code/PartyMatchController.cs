using System;

// BoardGameManager owns the replicated state. Arena play never edits the board graph.
public sealed class PartyMatchController
{
    readonly BoardGameManager match;
    readonly IMinigame[] games;
    readonly Dictionary<Guid,int> savedTiles = new();
    public const float BeatSeconds = 1.5f;
    public const float ReelStop = 2.45f;
    public const float RouletteSeconds = ReelStop + 1f;
    public const int Countdown = 3;
    public const float ResultsSeconds = 7.5f;

    public PartyMatchController(BoardGameManager match)
    {
        this.match=match;
        games=new IMinigame[]{new SignalRush(match),new FuseWatch(match),new LavaFloor(match),new CoinRain(match),new BumperPlatforms(match)}
            .Concat(Enum.GetValues<RivalMode>().Select(mode=>new RivalGame(match,mode)))
            .Append(new RiffTide(match)).Append(new PowderPier(match)).ToArray();
    }

    public IMinigame GameMode => games[match.ModeIndex];
    public int GameCount => games.Length;
    public IMinigame GameAt(int index) => games[index];
    public int Start()
    {
        savedTiles.Clear();
        foreach(var p in match.Players)
        {
            savedTiles[p.PlayerId]=p.CurrentTileIndex;
            p.ResetChallenge();
        }
        return Game.Random.Int(0,games.Length-1);
    }

    public void Award()
    {
        // Tied scores share the prize, but each player needs a unique turn.
        int order=0;
        foreach(var score in GameMode.GetPlacements().OrderBy(s=>s.Place).ThenBy(s=>s.Seat))
        {
            var p=match.Seats[score.Seat];
            if(!match.Practice) p.RollOrder=order++;
            p.Placement=score.Place;
            p.Prize=score.Coins;
            p.Coins+=p.Prize;
            if(p.Placement==1 && p.Prize>0) p.MinigameWins++;
        }
    }

    public void Restore()
    {
        foreach(var p in match.Players)
            if(savedTiles.TryGetValue(p.PlayerId,out var tile)) p.CurrentTileIndex=tile;
        savedTiles.Clear();
    }
}

public sealed partial class BoardGameManager
{
    public PartyMatchController Challenge { get; private set; }
    [Sync(SyncFlags.FromHost)] public int ModeIndex { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Beat { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Signal { get; private set; }
    public bool InArena => Phase is TurnPhase.IntroCountdown or TurnPhase.ActiveMatch
        or TurnPhase.MatchEnded or TurnPhase.ResultsScreen;
    public bool ChallengeVisible => InArena || Phase==TurnPhase.Roulette;
    public PartyPlayerState LocalPlayer => Players.FirstOrDefault(p=>p.PlayerId==Connection.Local.Id);

    [Sync(SyncFlags.FromHost)] public int CoinClaimant { get; private set; } = -1;
    public bool CoinTaken => CoinClaimant>=0 && (Challenge?.GameMode is SignalRush || (Challenge?.GameMode is FuseWatch && Signal==1));

    void NextSignal()
    {
        Beat++;
        CoinClaimant=-1;
        bool fourWay=Phase==TurnPhase.ActiveMatch && Challenge.GameMode is SignalRush;
        Signal=Game.Random.Int(0,fourWay ? SignalRush.Directions.Length-1 : 1);
        PlayCue("signal");
    }

    [Rpc.Host]
    public void Answer(int round,int beat,int input)
    {
        if (CoinTaken || beat<=0 || ActionMode || Challenge.GameMode is RiffTide || Phase!=TurnPhase.ActiveMatch || round!=Round || beat!=Beat || input<0 || input>=SignalRush.Directions.Length ||
            Elapsed>=Challenge.GameMode.Duration || Elapsed>=Beat*PartyMatchController.BeatSeconds) return;
        var p=Players.FirstOrDefault(x=>x.PlayerId==Rpc.Caller.Id);
        if (p==null || p.AnsweredBeat==beat || (ModeIndex==1 && input!=1)) return;
        // Only a correct answer closes an arrow. A miss locks just the responder.
        if((Challenge.GameMode is SignalRush && input==Signal) || (Challenge.GameMode is FuseWatch && Signal==1))
        {
            CoinClaimant=p.Seat;
            PlayCue("coin");
        }
        p.AnsweredBeat=beat;
        p.LastAnswer=input;
        p.LastDelta=Challenge.GameMode.Score(Signal,input);
        p.Points=Math.Max(0,p.Points+p.LastDelta);
    }

    void ReadChallengeInput()
    {
        if(Phase!=TurnPhase.ActiveMatch || LocalPlayer==null) return;
        if(Challenge.GameMode is RiffTide) { ReadFrets(); return; }
        if(ActionMode) { SendArenaInput(); return; }
        if(CoinTaken || LocalPlayer.AnsweredBeat==Beat) return;
        if(ModeIndex==0)
        {
            for(int i=0;i<SignalRush.Directions.Length;i++)
            {
                var direction=SignalRush.Directions[i];
                if(!Input.Keyboard.Pressed(direction.Key) && !Input.Keyboard.Pressed(direction.ArrowKey)) continue;
                Answer(Round,Beat,i);
                break;
            }
        }
        else if(Input.Pressed("Jump")) Answer(Round,Beat,1);
    }

    void TickChallenge()
    {
        switch(Phase)
        {
            case TurnPhase.RoundComplete when Elapsed>=1:
                ModeIndex=Challenge.Start();
                Beat=0;
                Enter(TurnPhase.Roulette);
                PlayCue("spin");
                PlayCue("result",PartyMatchController.ReelStop);
                break;
            case TurnPhase.Roulette when Elapsed>=PartyMatchController.RouletteSeconds:
                PrepareArena();
                Enter(TurnPhase.IntroCountdown);
                if(Challenge.GameMode is not RivalGame { Mode:RivalMode.Barrage })
                    for(int i=0;i<PartyMatchController.Countdown;i++) PlayCue("beep",i);
                break;
            case TurnPhase.IntroCountdown when Elapsed>=PartyMatchController.Countdown:
                Enter(TurnPhase.ActiveMatch);
                if(!ActionMode && Challenge.GameMode is not RiffTide) NextSignal();
                break;
            case TurnPhase.ActiveMatch:
                if(Challenge.GameMode is RiffTide) TickRiff();
                if((Elapsed>=Challenge.GameMode.Duration && Challenge.GameMode is not LavaFloor and not RivalGame { Mode:RivalMode.Fuse }) || SimulateArena())
                {
                    Enter(TurnPhase.MatchEnded);
                    Challenge.Award();
                    PlayCue("victory");
                }
                else if(!ActionMode && Challenge.GameMode is not RiffTide && Elapsed>=Beat*PartyMatchController.BeatSeconds) NextSignal();
                break;
            case TurnPhase.MatchEnded when Elapsed>=.6f:
                Enter(TurnPhase.ResultsScreen);
                break;
            case TurnPhase.ResultsScreen when Elapsed>=PartyMatchController.ResultsSeconds:
                Challenge.Restore();
                DummySeat=-1;
                if(Practice)
                {
                    Practice=false;
                    foreach(var p in Players) p.ResetMatch();
                    Enter(TurnPhase.WaitingForPlayers);
                    break;
                }
                if(Round>=TotalRounds) RevealBonus(0);
                else {Round++;Begin(TurnOrder.First());}
                break;
        }
    }
}
