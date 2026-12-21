using System;

public enum CoveItem { None, DoubleDice, SwapGlove, Magnet, Landmine, WarpPortal, Cannonball, PowderKeg, Cutpurse, Anchor, Hook, Sniper, Shotgun, BoxingGlove }

// Value semantics keep each host inventory change in a single network update.
public record struct PlayerItems(CoveItem First, CoveItem Second, CoveItem Third)
{
    public CoveItem this[int slot] => slot switch
    {
        0 => First, 1 => Second, 2 => Third, _ => CoveItem.None
    };
    public bool Full => Third != CoveItem.None;
    public CoveItem Last => Full ? Third : Second != CoveItem.None ? Second : First;
    public PlayerItems Add(CoveItem item) => First == CoveItem.None ? this with { First=item }
        : Second == CoveItem.None ? this with { Second=item }
        : Full ? this : this with { Third=item };
    public PlayerItems Remove(int slot) => slot switch
    {
        0 => new(Second,Third,CoveItem.None),
        1 => new(First,Third,CoveItem.None),
        2 => new(First,Second,CoveItem.None),
        _ => this
    };

    public static (string Name, string Effect) Info(CoveItem item) => item switch
    {
        CoveItem.DoubleDice => ("Double Dice", "Roll two six-sided dice"),
        CoveItem.SwapGlove => ("Swap Glove", "Trade places with a rival"),
        CoveItem.Magnet => ("Magnet", "Steal up to 8 coins"),
        CoveItem.Landmine => ("Landmine", "Next crossing costs 25 HP"),
        CoveItem.WarpPortal => ("Warp Portal", "Warp near the Kraken Cup"),
        CoveItem.Cannonball => ("Cannonball", "Hit one rival for 40 HP"),
        CoveItem.PowderKeg => ("Powder Keg", "Hit all nearby rivals for 25 HP each"),
        CoveItem.Cutpurse => ("Cutpurse", "Steal a random item"),
        CoveItem.Anchor => ("Anchor", "Limit each die to 1–3 on their next roll"),
        CoveItem.Sniper => ("Sniper", $"Hit a rival for {BoardGameManager.WeaponDamage(item)} HP"),
        CoveItem.Shotgun => ("Shotgun", $"Hit a rival for {BoardGameManager.WeaponDamage(item)} HP"),
        CoveItem.BoxingGlove => ("Boxing Glove", $"Punch for {BoardGameManager.WeaponDamage(item)} HP"),
        CoveItem.Hook => ("Hook", "Pull a rival onto your space"),
        _ => ("Empty", "")
    };

    public static CoveItem RandomItem(bool solo) => Game.Random.Int(0, solo ? 2 : 12) switch
    {
        0 => CoveItem.DoubleDice,
        1 => CoveItem.WarpPortal,
        2 => CoveItem.Landmine,
        3 => CoveItem.SwapGlove,
        4 => CoveItem.Magnet,
        5 => CoveItem.Cannonball,
        6 => CoveItem.PowderKeg,
        7 => CoveItem.Cutpurse,
        8 => CoveItem.Anchor,
        9 => CoveItem.Hook,
        10 => CoveItem.Sniper,
        11 => CoveItem.Shotgun,
        _ => CoveItem.BoxingGlove
    };
}

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int Altar { get; private set; } = -1;
    [Sync(SyncFlags.FromHost)] public bool UsedItem { get; private set; }
    [Sync(SyncFlags.FromHost)] public int SecondDie { get; private set; }
    [Sync(SyncFlags.FromHost)] public ulong Mines { get; private set; }
    public bool Mined(int id) => (Mines & (1UL << id)) != 0;

    void MoveTrophy()
    {
        var options = Tiles.Where(t => t.Type == BoardTileType.TrophyAltar && t.TileId != Altar).ToArray();
        if (options.Length > 0) Altar = options[Game.Random.Int(0,options.Length-1)].TileId;
    }

    [Rpc.Host]
    public void UseItem(int slot, CoveItem expected, int targetSeat)
    {
        if (Phase != TurnPhase.WaitingForRoll || UsedItem || Rpc.Caller.Id != CurrentPlayer?.PlayerId) return;
        var player = CurrentPlayer;
        var item = player.Inventory[slot];
        if (item == CoveItem.None || item != expected || RequiresAim(item)) return;
        var rival = Players.FirstOrDefault(p=>p.Seat == targetSeat && p!=player);
        var remaining=player.Inventory.Remove(slot);
        string effect;
        switch (item)
        {
            case CoveItem.DoubleDice:
                effect = "Double Dice";
                break;
            case CoveItem.SwapGlove:
                if (rival == null || rival.CurrentTileIndex == player.CurrentTileIndex) return;
                int origin = player.CurrentTileIndex;
                player.CurrentTileIndex = rival.CurrentTileIndex;
                rival.CurrentTileIndex = origin;
                CollectCoins(player);
                CollectCoins(rival);
                PlayCue("swap");
                effect = $"Swapped with {rival.DisplayName}";
                break;
            case CoveItem.Magnet:
                if (rival == null || rival.Coins <= 0) return;
                int amount = Math.Min(8,rival.Coins);
                player.Coins += amount;
                rival.Coins -= amount;
                PlayCue("magnet");
                effect = $"Stole {amount} from {rival.DisplayName}";
                break;
            case CoveItem.Landmine:
                if (Mined(player.CurrentTileIndex) || player.CurrentTileIndex == BoardBuilder.Graveyard) return;
                Mines |= 1UL << player.CurrentTileIndex;
                PlayCue("arm");
                effect = "Mine armed";
                break;
            case CoveItem.WarpPortal:
                // Pick an approach one or two steps upstream, including shortcut exits.
                var approaches = Tiles.Where(t => t.TileId!=player.CurrentTileIndex &&
                    t.NextTiles.Any(n => n.TileId==Altar || n.NextTiles.Any(x=>x.TileId==Altar))).ToArray();
                if (approaches.Length == 0) return;
                player.CurrentTileIndex = approaches[Game.Random.Int(0,approaches.Length-1)].TileId;
                CollectCoins(player);
                PlayCue("warp");
                effect = "Warped near the Kraken Cup";
                break;
            default:
                effect=Raid(item,rival,ref remaining);
                if(effect==null) return;
                break;
        }
        player.Inventory = remaining;
        if (item == CoveItem.Cutpurse) AcquiredItem = remaining.Last;
        player.ItemsUsed++;
        UsedItem = true;
        RollEffect = effect;
        if (item == CoveItem.DoubleDice) StartRoll(true);
    }

    void Arrive()
    {
        CollectCoins(CurrentPlayer);
        if (Mined(Destination))
        {
            PlayCue("mine");
            Mines &= ~(1UL << Destination);
            Result = "Landmine  ·  " + Damage(CurrentPlayer,25);
            if (CurrentPlayer.CurrentTileIndex == BoardBuilder.Graveyard)
            {
                Left = 0;
                Enter(TurnPhase.ResolvingTile);
            }
            else Enter(TurnPhase.MineHit);
            return;
        }
        CheckStop();
    }

    void CheckStop()
    {
        if (Destination == Altar) Enter(TurnPhase.AtChest);
        else if(Left>0 && Tiles[Destination].Type==BoardTileType.Bank)
        {
            int tax=Math.Min(3,CurrentPlayer.Coins);
            CurrentPlayer.Coins-=tax;
            Bank+=tax;
            Result=$"Bank deposit • -{tax} coins";
            if(tax>0) PlayCue("loss");
            Enter(TurnPhase.BankPass);
        }
        else ContinueTurn();
    }
}
