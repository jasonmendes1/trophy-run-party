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
    [Sync(SyncFlags.FromHost)] public int MinigameWins { get; set; }
    [Sync(SyncFlags.FromHost)] public PlayerItems Inventory { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Anchored { get; set; }
    [Sync(SyncFlags.FromHost)] public int ItemsUsed { get; set; }
    [Sync(SyncFlags.FromHost)] public int DamageTaken { get; set; }
    public string Damage(int amount)
    {
        DamageTaken += Math.Min(Health,amount);
        Health -= amount;
        if (Health > 0) return $"-{amount} HP";
        Health = 100;
        CurrentTileIndex = BoardBuilder.Graveyard;
        return "Respawned at the graveyard";
    }
    [Sync(SyncFlags.FromHost)] public int Points { get; set; }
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
    internal float VerticalSpeed, JumpReady;
    internal Vector3 Steering, Impulse;
    internal float InputUntil;
    internal int DashHits, TurnInput;
    public void ResetChallenge()
    {
        Eliminated=Running=false;
        Steering=Impulse=ArenaPosition=Vector3.Zero;
        Facing=Vector3.Forward;
        DashHits=TurnInput=0;
        DashReady=InputUntil=JumpHeight=VerticalSpeed=JumpReady=0;
        Points=AnsweredBeat=LastAnswer=LastDelta=Placement=Prize=0;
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
        CurrentTileIndex = Trophies = DamageTaken = MinigameWins = 0;
        Anchored = false;
        Inventory = default;
        ItemsUsed = 0;
        Coins = 10;
        Health = 100;
        IsTurnActive = false;
    }
}
