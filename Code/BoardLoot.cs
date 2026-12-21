using System;

public record struct CoinPile(int Tile,int Amount);

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public NetList<CoinPile> DroppedCoins { get; }=new();

    string Damage(PartyPlayerState victim,int amount)
    {
        victim.DamageTaken+=Math.Min(victim.Health,amount);
        victim.Health-=amount;
        if(victim.Health>0) return $"-{amount} HP";
        int lost=victim.Coins/2;
        if(lost>0)
        {
            victim.Coins-=lost;
            int tile=victim.CurrentTileIndex;
            for(int i=DroppedCoins.Count-1;i>=0;i--)
            {
                if(DroppedCoins[i].Tile!=tile) continue;
                lost+=DroppedCoins[i].Amount;
                DroppedCoins.RemoveAt(i);
            }
            DroppedCoins.Add(new(tile,lost));
        }
        victim.Health=100;
        victim.CurrentTileIndex=BoardBuilder.Graveyard;
        return lost>0 ? $"Respawned • {lost} coins on the ground" : "Respawned at the graveyard";
    }

    void CollectCoins(PartyPlayerState p)
    {
        for(int i=0;i<DroppedCoins.Count;i++)
        {
            var pile=DroppedCoins[i];
            if(pile.Tile!=p.CurrentTileIndex) continue;
            DroppedCoins.RemoveAt(i);
            p.Coins+=pile.Amount;
            PlayCue("coin");
            return;
        }
    }
}

public sealed partial class BoardView
{
    void ShowDroppedCoins()
    {
        foreach(var pile in match.DroppedCoins)
        {
            var center=match.Tiles[pile.Tile].WorldPosition+Vector3.Up*18;
            for(int i=0;i<Math.Min(5,pile.Amount);i++)
            {
                var pos=center+Rotation.FromYaw(72*i).Forward*27+Vector3.Up*(3*MathF.Sin(Time.Now*3+i));
                PlaceWorld(Asset(CoveMesh.Layer.GoldCoin),pos,new Color(1.7f,1.3f,.6f),Vector3.One*.67f)
                    .WorldRotation=Rotation.FromYaw(Time.Now*95+i*15);
            }
        }
    }
}
