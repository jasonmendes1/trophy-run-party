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
        if(!Networking.IsHost || (Networking.IsActive && Players.Count()<2) || Phase!=TurnPhase.WaitingForPlayers ||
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
        if(Challenge.GameMode is BumperPlatforms or RivalGame or PowderPier && Players.Count()==1)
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
        if(SnowView) { SendSnowInput(); return; }
        int x=(Input.Keyboard.Down("w")?1:0)-(Input.Keyboard.Down("s")?1:0);
        int y=(Input.Keyboard.Down("a")?1:0)-(Input.Keyboard.Down("d")?1:0);
        int turn=(Input.Keyboard.Down("left")?1:0)-(Input.Keyboard.Down("right")?1:0);
        if(Challenge.GameMode is PowderPier) turn=0;
        bool jetty=JettyView;
        if(jetty) turn=0;
        int key=x*3+y+4+turn*10;
        bool grabbing=jetty && Grabber?.Down==true;
        if(grabbing) key+=200;
        bool dash=!jetty && Challenge.GameMode is BumperPlatforms or RivalGame && (Input.Pressed("Attack1") || Input.Keyboard.Pressed("e"));
        bool punch=Challenge.GameMode is RivalGame { Mode:RivalMode.Crown } && Input.Pressed("Attack1");
        bool heldJump=Challenge.GameMode is RivalGame { Mode:RivalMode.Barrage or RivalMode.Crown } && Input.Down("Jump");
        if(heldJump) key+=100;
        bool jump=heldJump || (Challenge.GameMode is LavaFloor or CoinRain or RivalGame { Mode: not RivalMode.Fuse } && Input.Pressed("Jump"));
        if(Challenge.GameMode is PowderPier) jump=Input.Pressed("Jump") || Input.Keyboard.Pressed("space");
        if((!jump || heldJump) && !dash && previousInput==key && Time.Now<nextInput) return;
        previousInput=key;
        nextInput=Time.Now+(jetty && (x!=0 || y!=0)?.033f:.08f);
        Steer(Round,x,y,dash || grabbing,jump,turn,jetty?(int)MathF.Round(JettyYaw*10):0,punch);
    }

    [Rpc.Host]
    public void Steer(int round,int x,int y,bool dash,bool jump,int turn,int yawTenths,bool punch)
    {
        if(Phase!=TurnPhase.ActiveMatch || !ActionMode || round!=Round ||
            Challenge.GameMode is RivalGame { Mode:RivalMode.Snowball } ||
            x is <-1 or >1 || y is <-1 or >1) return;
        var p=Players.FirstOrDefault(q=>q.PlayerId==Rpc.Caller.Id);
        if(p==null || p.Eliminated || p.Falling || p.Hull==0 || p.StunnedUntil>Time.Now) return;
        if(Challenge.GameMode is PowderPier pier)
        {
            pier.Steer(p,x,y);
            if(jump) pier.Drop(p);
            return;
        }
        p.TurnInput=Math.Clamp(turn,-1,1);
        var axes=new Vector3(x,y,0);
        p.Steering=Challenge.GameMode is RivalGame { Mode:RivalMode.Barrage } ? axes : axes.Normal;
        if(Challenge.GameMode is RivalGame { Mode:RivalMode.Hurdles })
        {
            p.TurnInput=0;
            p.Steering=Rotation.FromYaw((yawTenths%3600)*.1f)*p.Steering;
            p.InputUntil=Time.Now+.32f;
            if(Grabber?.InputHeld(p,dash,jump)==true)
            {
                if(p.GrabberSeat>=0 && p.Steering.Length>.01f) p.Facing=p.Steering;
                return;
            }
            if(dash && x==0 && y==0) p.Facing=Rotation.FromYaw((yawTenths%3600)*.1f).Forward;
        }
        bool locked=Challenge.GameMode is RivalGame { Mode:RivalMode.Hill or RivalMode.Crown } && p.ActedAt>0 && Time.Now-p.ActedAt<.33f;
        if(!locked && Challenge.GameMode is not RivalGame { Vehicle:true } && (x!=0 || y!=0)) p.Facing=p.Steering;
        p.InputUntil=Time.Now+.32f;

        if(punch && Challenge.GameMode is RivalGame { Mode:RivalMode.Crown } court) court.Punch(p);
        else if(dash && Challenge.GameMode is RivalGame game && game.Mode!=RivalMode.Hurdles) game.Act(p);
        if(Challenge.GameMode is RivalGame rival)
        {
            if(rival.Mode==RivalMode.Crown)
            {
                if(jump) p.LeapUntil=Time.Now+.16f;
                return;
            }
            if(rival.Mode==RivalMode.Pearl && jump) p.Casting=false;
            if(rival.Mode==RivalMode.Barrage) p.Braking=jump;

            if(rival.Vehicle || rival.Mode is RivalMode.Pearl or RivalMode.Mines or RivalMode.Fuse) return;
        }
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
