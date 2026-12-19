using System;

// BoardGameManager owns the replicated state. Arena play never edits the board graph.
public sealed class PartyMatchController
{
    readonly BoardGameManager match;
    readonly IMinigame[] games;
    readonly Dictionary<Guid,int> savedTiles = new();
    public const float BeatSeconds = 1.5f;
    public const float RouletteSeconds = 2.25f;
    public const int Countdown = 3;
    public const int ResultsSeconds = 5;

    public PartyMatchController(BoardGameManager match)
    {
        this.match=match;
        games=new IMinigame[]{new SignalRush(match),new FuseWatch(match),new LavaFloor(match),new CoinRain(match),new BumperPlatforms(match)};
    }

    public IMinigame GameMode => games[match.ModeIndex];
    public string RouletteName => games[Math.Max(0,(int)(match.Elapsed*7))%games.Length].Name;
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
        foreach(var score in GameMode.GetPlacements())
        {
            var p=match.Seats[score.Seat];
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

    void NextSignal()
    {
        Beat++;
        if(Phase==TurnPhase.ActiveMatch && Challenge.GameMode is FuseWatch race) race.BeginBeat();
        Signal=Game.Random.Int(0,1);
        PlayCue("result");
    }

    [Rpc.Host]
    public void Answer(int round,int beat,int input)
    {
        if (ActionMode || Phase!=TurnPhase.ActiveMatch || round!=Round || beat!=Beat || input is <0 or >1 ||
            Elapsed>=Challenge.GameMode.Duration || Elapsed>=Beat*PartyMatchController.BeatSeconds) return;
        var p=Players.FirstOrDefault(x=>x.PlayerId==Rpc.Caller.Id);
        if (p==null || p.AnsweredBeat==beat || (ModeIndex==1 && input!=1)) return;
        p.AnsweredBeat=beat;
        p.LastAnswer=input;
        p.LastDelta=Challenge.GameMode.Score(Signal,input);
        p.Points=Math.Max(0,p.Points+p.LastDelta);
    }

    void ReadChallengeInput()
    {
        if(Phase!=TurnPhase.ActiveMatch || LocalPlayer==null) return;
        if(ActionMode) { SendArenaInput(); return; }
        if(LocalPlayer.AnsweredBeat==Beat) return;
        if(ModeIndex==0)
        {
            if(Input.Keyboard.Pressed("a")) Answer(Round,Beat,0);
            else if(Input.Keyboard.Pressed("d")) Answer(Round,Beat,1);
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
                break;
            case TurnPhase.Roulette when Elapsed>=PartyMatchController.RouletteSeconds:
                PrepareArena();
                Enter(TurnPhase.IntroCountdown);
                for(int i=0;i<PartyMatchController.Countdown;i++) PlayCue("beep",i);
                break;
            case TurnPhase.IntroCountdown when Elapsed>=PartyMatchController.Countdown:
                Enter(TurnPhase.ActiveMatch);
                if(!ActionMode) NextSignal();
                break;
            case TurnPhase.ActiveMatch:
                if(Elapsed>=Challenge.GameMode.Duration || SimulateArena())
                {
                    Enter(TurnPhase.MatchEnded);
                    Challenge.Award();
                    PlayCue("trophy");
                }
                else if(!ActionMode && Elapsed>=Beat*PartyMatchController.BeatSeconds) NextSignal();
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
                else {Round++;Begin(Players.First());}
                break;
        }
    }
}
