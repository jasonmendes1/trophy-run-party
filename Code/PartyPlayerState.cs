using System;


public sealed class PartyPlayerState : Component
{
    [Sync(SyncFlags.FromHost)] public int Character { get; set; }
    [Property] public Model CustomPawnModel { get; set; }
    [Property] public Material PawnMaterial { get; set; }
    [Property] public int Seat { get; set; }
    [Sync(SyncFlags.FromHost)] public Guid PlayerId { get; set; }
    [Sync(SyncFlags.FromHost)] public string DisplayName { get; set; }
    [Sync(SyncFlags.FromHost)] public Color ColorTint { get; set; }
    [Sync(SyncFlags.FromHost)] public int CurrentTileIndex { get; set; }
    [Sync(SyncFlags.FromHost)] public int Coins { get; set; } = 10;
    [Sync(SyncFlags.FromHost)] public int Trophies { get; set; }
    [Sync(SyncFlags.FromHost)] public int Health { get; set; } = 100;
    [Sync(SyncFlags.FromHost)] public bool IsTurnActive { get; set; }
    // Board duels reset challenge scores, but must preserve this round's roll order.
    [Sync(SyncFlags.FromHost)] public int RollOrder { get; set; }
    [Sync(SyncFlags.FromHost)] public int MinigameWins { get; set; }
    [Sync(SyncFlags.FromHost)] public PlayerItems Inventory { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Anchored { get; set; }
    [Sync(SyncFlags.FromHost)] public int ItemsUsed { get; set; }
    [Sync(SyncFlags.FromHost)] public int DamageTaken { get; set; }
    [Sync(SyncFlags.FromHost)] public int Points { get; set; }
    [Sync(SyncFlags.FromHost)] public int PierCapacity { get; set; }
    [Sync(SyncFlags.FromHost)] public int PierSpeed { get; set; }
    [Sync(SyncFlags.FromHost)] public RiffState Riff { get; set; }
    [Sync(SyncFlags.FromHost)] public int AnsweredBeat { get; set; }
    [Sync(SyncFlags.FromHost)] public int LastAnswer { get; set; }
    [Sync(SyncFlags.FromHost)] public int LastDelta { get; set; }
    [Sync(SyncFlags.FromHost)] public int Placement { get; set; }
    [Sync(SyncFlags.FromHost)] public int Prize { get; set; }
    [Sync(SyncFlags.FromHost)] public Vector3 ArenaPosition { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Eliminated { get; set; }
    [Sync(SyncFlags.FromHost)] public float DashReady { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Running { get; set; }
    [Sync(SyncFlags.FromHost)] public Vector3 Facing { get; set; }
    [Sync(SyncFlags.FromHost)] public float JumpHeight { get; set; }
    public bool Falling => ArenaPosition.z < 0 && !Eliminated;
    [Sync(SyncFlags.FromHost)] public int Hull {get;set;}=RivalGame.FullHull;
    [Sync(SyncFlags.FromHost)] public float SinkStarted {get;set;}
    [Sync(SyncFlags.FromHost)] public float Speed {get;set;}
    [Sync(SyncFlags.FromHost)] public float Lean {get;set;}
    [Sync(SyncFlags.FromHost)] public float SpinUntil {get;set;}
    [Sync(SyncFlags.FromHost)] public float BoostUntil {get;set;}
    [Sync(SyncFlags.FromHost)] public float ShieldUntil {get;set;}
    [Sync(SyncFlags.FromHost)] public float Hook {get;set;}
    [Sync(SyncFlags.FromHost)] public float ActedAt {get;set;}
    [Sync(SyncFlags.FromHost)] public int HoldingSeat {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public int GrabberSeat {get;set;}=-1;
    [Sync(SyncFlags.FromHost)] public bool Reaching {get;set;}
    [Sync(SyncFlags.FromHost)] public bool CarryingProp {get;set;}
    [Sync(SyncFlags.FromHost)] public float Struggle {get;set;}
    internal bool GrabHeld;
    internal float GrabStarted, NextStruggle;
    internal Rigidbody HeldBody;
    public bool Linked => HoldingSeat>=0 || GrabberSeat>=0;
    internal void ClearGrab()
    {
        HoldingSeat=GrabberSeat=-1;
        Reaching=CarryingProp=GrabHeld=false;
        Struggle=GrabStarted=NextStruggle=0;
        HeldBody=null;
    }
    [Sync(SyncFlags.FromHost)] public int Gear {get;set;}
    [Sync(SyncFlags.FromHost)] public float ItemReadyAt {get;set;}
    [Sync(SyncFlags.FromHost)] public bool Drifting {get;set;}
    [Sync(SyncFlags.FromHost)] public int Cargo {get;set;}
    [Sync(SyncFlags.FromHost)] public float StunnedUntil {get;set;}
    [Sync(SyncFlags.FromHost)] public float PunchReady {get;set;}
    internal int ShoveHits;
    [Sync(SyncFlags.FromHost)] public bool DriftReady {get;set;}
    [Sync(SyncFlags.FromHost)] public bool Drafting {get;set;}
    internal KartMotion Kart;
    [Sync(SyncFlags.FromHost)] public float KartAngle {get;set;}
    internal bool Casting,Braking;
    internal float LaunchLevel,LeapUntil;
    internal float VerticalSpeed, JumpReady;
    internal Vector3 Steering, Impulse;
    internal float InputUntil;
    [Sync(SyncFlags.FromHost)] public float SnowReturn {get;set;}
    internal bool WantsCrouch;
    [Sync(SyncFlags.FromHost)] public float SnowDuck {get;set;}
    [Sync(SyncFlags.FromHost)] public float SnowScored {get;set;}
    internal int DashHits, TurnInput;
    public void ResetChallenge()
    {
        WantsCrouch=false;
        SnowDuck=SnowReturn=SnowScored=0;
        StunnedUntil=PunchReady=ActedAt=LeapUntil=0;
        ClearGrab();
        ShoveHits=0;
        Hull=RivalGame.FullHull;
        SinkStarted=LaunchLevel=LeapUntil=0;
        Eliminated=Running=false;
        Steering=Impulse=ArenaPosition=Vector3.Zero;
        Facing=Vector3.Forward;
        DashHits=TurnInput=0;
        DashReady=InputUntil=JumpHeight=VerticalSpeed=JumpReady=0;
        Points=AnsweredBeat=LastAnswer=LastDelta=Placement=Prize=0;
        Riff=default;
    }
    public bool Occupied => PlayerId != Guid.Empty;

    public string GiveItem(bool solo)
    {
        if(Inventory.Full) return "Inventory full";
        var item=PlayerItems.RandomItem(solo);
        Inventory=Inventory.Add(item);
        return $"{PlayerItems.Info(item).Name} acquired";
    }

    public void ResetMatch()
    {
        ResetChallenge();
        RollOrder = Seat;
        CurrentTileIndex = Trophies = DamageTaken = MinigameWins = 0;
        Anchored = false;
        Inventory = default;
        ItemsUsed = 0;
        Coins = 10;
        Health = 100;
        IsTurnActive = false;
    }
}
