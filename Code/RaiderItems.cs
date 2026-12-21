using System;

public sealed partial class BoardGameManager
{
    // Count board links in either direction, including both paths at a fork.
    int[] distances;
    int origin=-1;
    public int DistanceTo(PartyPlayerState target)
    {
        int start=CurrentPlayer.CurrentTileIndex;
        if(origin!=start || distances==null)
        {
            distances=Enumerable.Repeat(int.MaxValue,Tiles.Length).ToArray();
            distances[start]=0;
            var queue=new Queue<BoardTile>();
            queue.Enqueue(Tiles[start]);
            while(queue.Count>0)
            {
                var tile=queue.Dequeue();
                foreach(var adjacent in tile.NextTiles.Concat(Tiles.Where(t=>t.NextTiles.Contains(tile))))
                {
                    if(distances[adjacent.TileId]!=int.MaxValue) continue;
                    distances[adjacent.TileId]=distances[tile.TileId]+1;
                    queue.Enqueue(adjacent);
                }
            }
            origin=start;
        }
        return distances[target.CurrentTileIndex];
    }

    public static int Range(CoveItem item) => item switch
    {
        CoveItem.Cannonball or CoveItem.Hook => 5,
        CoveItem.Anchor => 4,
        CoveItem.Cutpurse or CoveItem.Sniper => 3,
        CoveItem.Shotgun => 1,
        CoveItem.PowderKeg => 2,
        _ => 0
    };

    public static bool NeedsRival(CoveItem item) => Range(item)>0 || item is CoveItem.BoxingGlove or CoveItem.Magnet or CoveItem.SwapGlove;

    public IEnumerable<PartyPlayerState> Targets(CoveItem item)
    {
        var player=CurrentPlayer;
        int range=Range(item);
        return Players.Where(p=>p!=player && (item is CoveItem.Magnet or CoveItem.SwapGlove || DistanceTo(p)<=range) && (item switch
        {
            CoveItem.Magnet => p.Coins>0,
            CoveItem.SwapGlove or CoveItem.Hook => p.CurrentTileIndex!=player.CurrentTileIndex,
            CoveItem.Cutpurse => p.Inventory.First!=CoveItem.None,
            CoveItem.Anchor => !p.Anchored,
            _ => true
        })).OrderBy(DistanceTo);
    }

    string Raid(CoveItem item,PartyPlayerState rival,ref PlayerItems remaining)
    {
        var targets=Targets(item).ToArray();
        if(targets.Length==0 || (item!=CoveItem.PowderKeg && !targets.Contains(rival))) return null;
        switch(item)
        {
            case CoveItem.Sniper:
            case CoveItem.Shotgun:
            case CoveItem.BoxingGlove:
                return StartStrike(rival,item);
            case CoveItem.Cannonball:
                Impact(rival.CurrentTileIndex);
                PlayCue("broadside");
                PlayCue("timber", .08f);
                return $"Cannonball hit {rival.DisplayName} • {rival.Damage(40)}";
            case CoveItem.PowderKeg:
                Impact(CurrentPlayer.CurrentTileIndex);
                foreach(var victim in targets) victim.Damage(25);
                PlayCue("keg");
                return $"Powder Keg • -25 HP to {targets.Length} {(targets.Length==1?"rival":"rivals")}";
            case CoveItem.Cutpurse:
                int count=rival.Inventory.Full ? 3 : rival.Inventory.Second==CoveItem.None ? 1 : 2;
                int index=Game.Random.Int(0,count-1);
                var stolen=rival.Inventory[index];
                rival.Inventory=rival.Inventory.Remove(index);
                remaining=remaining.Add(stolen);
                PlayCue("steal");
                return $"Stole {PlayerItems.Info(stolen).Name} from {rival.DisplayName}";
            case CoveItem.Anchor:
                rival.Anchored=true;
                PlayCue("anchor");
                return $"{rival.DisplayName} anchored • Next die rolls 1–3";
            case CoveItem.Hook:
                rival.CurrentTileIndex=CurrentPlayer.CurrentTileIndex;
                PlayCue("hook");
                return $"Hooked {rival.DisplayName} onto your space";
            default: return null;
        }
    }

    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    void Impact(int tile)
    {
        if(!Application.IsDedicatedServer) GetComponent<BoardView>()?.Blast(Tiles[tile].WorldPosition+Vector3.Up*36);
    }
}
