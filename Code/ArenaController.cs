using System;

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public NetList<float> CollapseAt {get;} = new();
    [Sync(SyncFlags.FromHost)] public NetList<RainDrop> Drops {get;} = new();
    [Sync(SyncFlags.FromHost)] public int DummySeat {get; private set;} = -1;
    [Sync(SyncFlags.FromHost)] public bool Practice {get; private set;}
    [Sync(SyncFlags.FromHost)] public bool MultipleFighters {get; private set;}
    public IEnumerable<PartyPlayerState> Combatants => Seats.Where(p=>p.Occupied || p.Seat==DummySeat);
    public bool ActionMode => Challenge?.GameMode is ActionMinigame;
    public bool Survival => Challenge?.GameMode is SurvivalGame;
    float nextInput;
    int previousInput;
    float simulated;

    public void PracticeGame(int index)
    {
        if(!Networking.IsHost || Networking.IsActive || Phase!=TurnPhase.WaitingForPlayers ||
            !Players.Any() || index<0 || index>=Challenge.GameCount) return;
        Practice=true;
        Challenge.Start();
        ModeIndex=index;
        Beat=0;
        PrepareArena();
        Enter(TurnPhase.IntroCountdown);
    }

    void PrepareArena()
    {
        CollapseAt.Clear();
        Drops.Clear();
        Shots.Clear();
        Ink.Clear();
        DummySeat=-1;
        if(Challenge.GameMode is BumperPlatforms or RivalGame && Players.Count()==1)
        {
            var dummy=Seats.First(p=>!p.Occupied);
            DummySeat=dummy.Seat;
            dummy.ResetChallenge();
            dummy.Character=(Players.First().Character+1)%Crew.Length;
            dummy.ColorTint=Color.White;
        }
        MultipleFighters=Combatants.Count()>1;
        simulated=nextInput=0;
        previousInput=-1;
        if(Challenge.GameMode is ActionMinigame game) game.Prepare();
    }

    void SendArenaInput()
    {
        if(LocalPlayer.Eliminated || LocalPlayer.Falling) return;
        int x=(Input.Keyboard.Down("w")?1:0)-(Input.Keyboard.Down("s")?1:0);
        int y=(Input.Keyboard.Down("a")?1:0)-(Input.Keyboard.Down("d")?1:0);
        int turn=(Input.Keyboard.Down("left")?1:0)-(Input.Keyboard.Down("right")?1:0);
        int key=x*3+y+4+turn*10;
        bool dash=Challenge.GameMode is BumperPlatforms or RivalGame && (Input.Pressed("Attack1") || Input.Keyboard.Pressed("e"));
        bool jump=Challenge.GameMode is LavaFloor or CoinRain or RivalGame && Input.Pressed("Jump");
        if(!jump && !dash && previousInput==key && Time.Now<nextInput) return;
        previousInput=key;
        nextInput=Time.Now+.08f;
        Steer(Round,x,y,dash,jump,turn);
    }

    [Rpc.Host]
    public void Steer(int round,int x,int y,bool dash,bool jump,int turn)
    {
        if(Phase!=TurnPhase.ActiveMatch || !ActionMode || round!=Round ||
            x is <-1 or >1 || y is <-1 or >1) return;
        var p=Players.FirstOrDefault(q=>q.PlayerId==Rpc.Caller.Id);
        if(p==null || p.Eliminated || p.Falling) return;
        p.TurnInput=Math.Clamp(turn,-1,1);
        p.Steering=new Vector3(x,y,0).Normal;
        if(x!=0 || y!=0) p.Facing=p.Steering;
        p.InputUntil=Time.Now+.32f;
        if(dash && Challenge.GameMode is RivalGame game) game.Act(p);
        if(jump && Challenge.GameMode is LavaFloor or CoinRain or RivalGame && p.JumpHeight==0 && Time.Now>=p.JumpReady)
        {
            // A 0.7s flight clears one missing tile at normal running speed.
            p.VerticalSpeed=560;
            p.JumpReady=Time.Now+.82f;
            PlayCue("hop");
        }
        if(dash && Challenge.GameMode is BumperPlatforms && p.DashReady<=Time.Now)
        {
            BumperPlatforms.Dash(p);
            PlayCue("dash");
        }
    }

    bool SimulateArena()
    {
        if(Challenge.GameMode is not ActionMinigame game) return false;
        // Bound each collision step so a dash cannot skip a player on a slow frame.
        simulated=Math.Max(simulated,Elapsed-.15f);
        while(simulated<Elapsed-.0001f)
        {
            float step=Math.Min(1/90f,Elapsed-simulated);
            simulated+=step;
            if(game.Step(step)) return true;
        }
        return false;
    }
}
