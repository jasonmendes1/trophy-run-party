using System;

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public CoveItem Weapon { get; private set; }
    [Sync(SyncFlags.FromHost)] public int VictimSeat { get; private set; }
    [Sync(SyncFlags.FromHost)] public int StrikeTile { get; private set; }
    public bool Hazard => Weapon == CoveItem.None;
    public bool Eruption => Hazard && Tiles[StrikeTile].Type == BoardTileType.Lava;
    public float ContactTime => Hazard ? 1.38f : .65f;
    public const int LavaDamage = 20, ShipDamage = 30;
    public static int WeaponDamage(CoveItem item) => item switch
    {
        CoveItem.Cannonball => 40, CoveItem.Sniper => 25, CoveItem.Shotgun => 40, CoveItem.BoxingGlove => 55,
        _ => 0
    };

    [Sync(SyncFlags.FromHost)] public bool StrikeLanded { get; private set; }
    string StartStrike(PartyPlayerState victim, CoveItem weapon)
    {
        Weapon = weapon;
        VictimSeat = victim?.Seat ?? -1;
        StrikeTile = victim?.CurrentTileIndex ?? -1;
        StrikeLanded = false;
        Result = Hazard ? (Eruption ? "Volcano erupting!" : "Incoming cannonball!")
            : $"{PlayerItems.Info(weapon).Name} • {victim?.DisplayName ?? "Miss!"}";
        Enter(TurnPhase.Strike);
        // Line up the first transient with the muzzle flash or glove swing.
        if (Eruption) PlayCue("eruption");
        else if (Hazard)
        {
            PlayCue("broadside", .28f);
            PlayCue("flyby", ContactTime - .61f);
        }
        else PlayCue(weapon switch {
            CoveItem.Cannonball => "broadside", CoveItem.Sniper => "rifle", CoveItem.Shotgun => "scatter", _ => "swing"
        }, ContactTime - .18f);
        return Result;
    }

    void TickStrike()
    {
        if (Elapsed < ContactTime) return;
        var victim = VictimSeat<0 ? null : Seats[VictimSeat];
        if (!StrikeLanded)
        {
            StrikeLanded = true;
            if (victim==null) Result = "Miss!";
            else if (victim.Occupied)
            {
                int damage = Hazard ? (Eruption ? LavaDamage : ShipDamage) : WeaponDamage(Weapon);
                string source = Hazard ? (Eruption ? "Lava" : "Ship cannon") : PlayerItems.Info(Weapon).Name;
                Result = $"{source} • {victim.DisplayName} • {Damage(victim,damage)}";
                switch (Weapon)
                {
                    case CoveItem.Cannonball:
                        PlayCue("timber");
                        break;
                    case CoveItem.Sniper:
                        PlayCue("bullet");
                        PlayCue("brass", .4f);
                        break;
                    case CoveItem.Shotgun:
                        PlayCue("pellets");
                        PlayCue("rack", .37f);
                        break;
                    case CoveItem.BoxingGlove:
                        PlayCue("punch");
                        break;
                    default:
                        PlayCue(Eruption ? "lavahiss" : "timber");
                        break;
                }
            }
            else Result = "Target left the game";
            if (!Hazard) RollEffect = Result;
        }
        if (Elapsed < ContactTime + 1.42f) return;
        if (Hazard) Advance(CurrentPlayer);
        else Enter(TurnPhase.WaitingForRoll);
    }
}
