using System;
using Sandbox.Network;

public enum TurnPhase { WaitingForPlayers, PlayerTurnIntro, WaitingForRoll, Rolling, Moving, ChoosingBranch, AtChest, MineHit, ResolvingTile, RoundComplete, Roulette, IntroCountdown, ActiveMatch, MatchEnded, ResultsScreen, Bonus, Finished, Spin, BankPass, PickDuel, Battle, TrophyReward, Strike, HighTide }

public sealed partial class BoardGameManager : Component
{
    public static readonly string[] Crew = { "Captain", "Pinch", "Skipper", "Inky" };
    public static readonly Color[] Palette = { new(1,.32f,.22f), new(.15f,.78f,1), new(1,.8f,.14f),
        new(.23f,1,.6f), new(.72f,.42f,1), new(1,.37f,.73f), new(.94f,.99f,1), new(1,.55f,.15f) };

    public PartyPlayerState[] Seats { get; private set; }
    public BoardTile[] Tiles { get; private set; }
    public IEnumerable<PartyPlayerState> Players => Seats.Where( p => p.Occupied );
    public IEnumerable<PartyPlayerState> TurnOrder => Players.OrderBy(p => p.RollOrder);
    public PartyPlayerState CurrentPlayer => Seats?.FirstOrDefault( p => p.IsTurnActive );
    public bool MyTurn => CurrentPlayer != null && CurrentPlayer.PlayerId == Connection.Local.Id;
    [Sync(SyncFlags.FromHost)] public TurnPhase Phase { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Round { get; private set; }
    [Sync(SyncFlags.FromHost)] public int TotalRounds { get; private set; } = 10;
    [Sync(SyncFlags.FromHost)] public int Roll { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Left { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Destination { get; private set; }
    [Sync(SyncFlags.FromHost)] public float Started { get; private set; }
    [Sync(SyncFlags.FromHost)] public string Result { get; private set; }
    [Sync(SyncFlags.FromHost)] public string RollEffect { get; private set; }
    [Sync(SyncFlags.FromHost)] public CoveItem AcquiredItem { get; private set; }
    public const int DieSides = 8;
    public const int TrophyCost = 25;
    public float Elapsed => Time.Now - Started;
    public const float StepDuration = .72f;
    public const float TossStart=.49f, TossTime=1.15f, RollDuration=TossStart+TossTime+.77f;

    internal PlayerGrabber Grabber => GetComponent<PlayerGrabber>(true);

    protected override void OnStart()
    {
        Challenge = new PartyMatchController(this);
        Seats = GetComponents<PartyPlayerState>().OrderBy( p => p.Seat ).ToArray();
        Tiles = Scene.GetAllComponents<BoardTile>().OrderBy( t => t.TileId ).ToArray();
        foreach (var tile in Tiles)
            if (BoardSpaces.At(tile.TileId) is BoardTileType.Lava or BoardTileType.Broadside)
                tile.Type = BoardSpaces.At(tile.TileId);
        if ( Networking.IsHost ) RefreshSeats();
    }

    void RefreshSeats()
    {
        foreach ( var p in Players.ToArray() )
        {
            if ( Connection.All.Any( c => c.Id == p.PlayerId ) ) continue;
            p.ClearGrab();
            p.PlayerId = Guid.Empty;
            if ( p.IsTurnActive && Phase!=TurnPhase.Battle ) Advance( p );
        }
        if ( !Players.Any() )
        {
            foreach(var seat in Seats) seat.IsTurnActive=false;
            Enter( TurnPhase.WaitingForPlayers );
        }
        if ( Phase != TurnPhase.WaitingForPlayers ) return;
        foreach ( var c in Connection.All.Where( c => !c.IsDedicatedServer ) )
        {
            if ( Players.Any( p => p.PlayerId == c.Id ) ) continue;
            var seat = Seats.FirstOrDefault( p => !p.Occupied );
            if ( seat == null ) break;
            seat.ResetMatch();
            seat.Character = seat.Seat % Crew.Length;
            seat.DisplayName = c.DisplayName;
            seat.ColorTint = Palette.First( color => !Players.Any( p => p.ColorTint == color ) );
            seat.PlayerId = c.Id;
        }
    }

    public void OpenLobby()
    {
        if ( Networking.IsHost && !Networking.IsActive && Phase == TurnPhase.WaitingForPlayers )
            Networking.CreateLobby( new LobbyConfig { MaxPlayers = 4, Privacy = LobbyPrivacy.FriendsOnly } );
    }

    public void LeaveLobby()
    {
        if ( Phase == TurnPhase.WaitingForPlayers && Networking.IsHost && Networking.IsActive )
            Networking.Disconnect();
    }

    [Rpc.Host]
    public void PickColor( int index )
    {
        if ( Phase != TurnPhase.WaitingForPlayers || index < 0 || index >= Palette.Length ) return;
        var seat = Players.FirstOrDefault( p => p.PlayerId == Rpc.Caller.Id );
        if ( seat != null && !Players.Any( p => p.ColorTint == Palette[index] ) ) seat.ColorTint = Palette[index];
    }

    [Rpc.Host]
    public void PickCharacter(int index)
    {
        if (Phase != TurnPhase.WaitingForPlayers || index < 0 || index >= Crew.Length) return;
        var seat = Players.FirstOrDefault(p => p.PlayerId == Rpc.Caller.Id);
        if (seat != null) seat.Character = index;
    }

    public void SetRounds( int count )
    {
        if ( Networking.IsHost && Phase == TurnPhase.WaitingForPlayers && count is 5 or 10 or 15 ) TotalRounds = count;
    }

    public void StartMatch()
    {
        if ( !Networking.IsHost || Phase != TurnPhase.WaitingForPlayers || !Players.Any() ) return;
        if ( Players.Count() < 2 && Networking.IsActive ) return;
        foreach ( var p in Players ) p.ResetMatch();
        DroppedCoins.Clear();
        Bank=Pot=Contestants=0;
        Mines = 0;
        Altar = -1;
        MoveTrophy();
        Round = 1;
        Begin( TurnOrder.First() );
    }

    public void ReturnToLobby()
    {
        if ( !Networking.IsHost || Phase != TurnPhase.Finished ) return;
        foreach ( var p in Players ) p.ResetMatch();
        Enter( TurnPhase.WaitingForPlayers );
    }

    void Enter( TurnPhase next )
    {
        if(Phase==TurnPhase.ActiveMatch && Challenge?.GameMode is RivalGame { Mode:RivalMode.Hurdles })
            foreach(var p in Seats) p.ClearGrab();
        Started = Time.Now;
        Phase = next;
        switch (next)
        {
            case TurnPhase.PlayerTurnIntro: PlayCue("turn"); break;
            case TurnPhase.Rolling:
                PlayCue(SecondDie > 0 ? "double" : "dice");
                PlayCue("settle",TossStart+TossTime);
                break;
            case TurnPhase.Moving:
                // Low beach routes have softer footing than the raised walkways.
                PlayCue(Destination is >= 0 and <= 8 or >= 33 and <= 38 or >= 55 and <= 57 ? "sand" : "walk");
                break;
            case TurnPhase.AtChest: PlayCue("chest"); break;
        }
    }

    void Begin( PartyPlayerState p )
    {
        p.IsTurnActive = true;
        Roll = Left = SecondDie = 0;
        UsedItem = false;
        AcquiredItem = CoveItem.None;
        RollEffect = "";
        Enter( TurnPhase.PlayerTurnIntro );
    }

    [Rpc.Host]
    public void RollDice()
    {
        if ( Phase != TurnPhase.WaitingForRoll || CurrentPlayer?.PlayerId != Rpc.Caller.Id ) return;
        StartRoll(false);
    }

    void StartRoll(bool twice)
    {
        AcquiredItem = CoveItem.None;
        int sides=twice ? 6 : DieSides;
        if(CurrentPlayer.Anchored)
        {
            sides=3;
            CurrentPlayer.Anchored=false;
            RollEffect=twice ? "Anchored • Two dice, 1–3 each" : "Anchored • 1–3";
        }
        SecondDie = twice ? Game.Random.Int(1,sides) : 0;
        Roll = Game.Random.Int(1,sides) + SecondDie;
        Left = Roll;
        Enter( TurnPhase.Rolling );
    }

    [Rpc.Host]
    public void Choose( int path )
    {
        if ( Phase != TurnPhase.ChoosingBranch || CurrentPlayer?.PlayerId != Rpc.Caller.Id ) return;
        Step( path );
    }

    void Step( int path = -1 )
    {
        var exits = Tiles[CurrentPlayer.CurrentTileIndex].NextTiles;
        if ( exits.Count > 1 && path == -1 ) { Enter( TurnPhase.ChoosingBranch ); return; }
        if ( path < -1 || path >= exits.Count ) return;
        Destination = exits[Math.Max(0,path)].TileId;
        Enter( TurnPhase.Moving );
    }

    public const float TrophyCredit = 3.15f;
    public const float TrophyDuration = 4.1f;

    [Rpc.Host]
    public void Chest(bool buy)
    {
        if (Phase != TurnPhase.AtChest || CurrentPlayer?.PlayerId != Rpc.Caller.Id) return;
        if (buy && CurrentPlayer.Coins >= TrophyCost)
        {
            CurrentPlayer.Coins -= TrophyCost;
            CurrentPlayer.Trophies++;
            MoveTrophy();
            Result=$"Next Kraken Cup at {TrophyLocation}";
            Enter(TurnPhase.TrophyReward);
            PlayCue("purchase");
            PlayCue("trophy",.35f);
            PlayCue("credit",TrophyCredit);
            return;
        }
        Result="Trophy skipped";
        LeaveTrophy();
    }

    void LeaveTrophy()
    {
        if(Left>0) Step();
        else Enter(TurnPhase.ResolvingTile);
    }

    void ContinueTurn()
    {
        if (Left > 0) { Step(); return; }
        switch(Tiles[Destination].Type)
        {
            case BoardTileType.Event:
                Result=ShiftTrophy();
                Enter(TurnPhase.HighTide);
                return;
            case BoardTileType.Lava:
            case BoardTileType.Broadside:
                StartStrike(CurrentPlayer, CoveItem.None);
                return;
            case BoardTileType.Bank:
                Result=$"Bank payout • +{Bank} coins";
                CurrentPlayer.Coins+=Bank;
                Bank=0;
                PlayCue("payout");
                break;
            case BoardTileType.Chance when Players.Count()<2:
                Result="Swap needs two players";
                break;
            case BoardTileType.Lucky:
            case BoardTileType.Chance:
                SpinStop=Game.Random.Int(16,19);
                Enter(TurnPhase.Spin);
                PlayCue("spin");
                return;
            case BoardTileType.Battle:
                StartBattle(null);
                return;
            case BoardTileType.Duel:
                if(Players.Any(p=>p!=CurrentPlayer && Stake(p)>0)) { Enter(TurnPhase.PickDuel); return; }
                Result="Duel needs two players with coins";
                break;
            default:
                var previous = CurrentPlayer.Inventory;
                Result = Tiles[Destination].Resolve(CurrentPlayer,this);
                if (CurrentPlayer.Inventory != previous)
                    AcquiredItem = CurrentPlayer.Inventory.Last;
                break;
        }
        Enter(TurnPhase.ResolvingTile);
    }

    void Advance( PartyPlayerState p )
    {
        p.IsTurnActive = false;
        var next = TurnOrder.FirstOrDefault( x => x.RollOrder > p.RollOrder );
        if ( next == null ) Enter( TurnPhase.RoundComplete );
        else Begin( next );
    }

    readonly MusicManager music = new();
    protected override void OnDisabled() => music.Stop();

    protected override void OnUpdate()
    {
        if(!Aiming) CancelAim();
        music.Update(this);
        if(MenuOpen && (Ceremony || Phase==TurnPhase.WaitingForPlayers)) CloseGameMenu();
        UpdateSnowLook();
        UpdateJettyLook();
        UpdateKartLook();
        if(MenuOpen && !Networking.IsActive) return;
        if(Phase!=TurnPhase.ActiveMatch) LocalFrets=0;
        if(!MenuOpen || Challenge?.GameMode is RiffTide) ReadChallengeInput();
        if(!MenuOpen && Phase==TurnPhase.Battle && Beat>0 && Fighting)
        {
            if(Input.Keyboard.Pressed("a")) HitSignal(Beat,0);
            else if(Input.Keyboard.Pressed("d")) HitSignal(Beat,1);
        }
        if ( !MenuOpen && Phase == TurnPhase.WaitingForRoll && MyTurn && !Aiming && Input.Pressed("Jump") )
            RollDice();
        if ( !Networking.IsHost ) return;
        RefreshSeats();
        switch ( Phase )
        {
            case TurnPhase.Strike: TickStrike(); break;
            case TurnPhase.PlayerTurnIntro when Elapsed >= .65f: Enter( TurnPhase.WaitingForRoll ); break;
            case TurnPhase.Rolling when Elapsed >= RollDuration:
                Step();
                break;
            case TurnPhase.Moving when Elapsed >= StepDuration:
                if(Left==1) PlayCue("land");
                CurrentPlayer.CurrentTileIndex = Destination;
                Left--;
                Arrive();
                break;
            case TurnPhase.MineHit when Elapsed >= 1.1f:
                CheckStop();
                break;
            case TurnPhase.TrophyReward when Elapsed>=TrophyDuration:
                if(Left>0) Step();
                else Advance(CurrentPlayer);
                break;
            case TurnPhase.AtChest when CurrentPlayer.Coins < TrophyCost && Elapsed >= 1.4f:
                Result="Need 25 coins for a Kraken Cup";
                LeaveTrophy();
                break;
            case TurnPhase.BankPass when Elapsed>=1: Step(); break;
            case TurnPhase.Spin when Elapsed>=2.7f: FinishSpin(); break;
            case TurnPhase.Battle: TickBattle(); break;
            case TurnPhase.PickDuel when !Players.Any(p=>p!=CurrentPlayer && Stake(p)>0): Advance(CurrentPlayer); break;
            case TurnPhase.HighTide when Elapsed >= 3.9f:
            case TurnPhase.ResolvingTile when Elapsed >= 2f: Advance( Seats.First(p=>p.IsTurnActive) ); break;
            case TurnPhase.Bonus when Elapsed>=3: RevealBonus(AwardIndex+1); break;
            default: TickChallenge(); break;
        }
    }
}
