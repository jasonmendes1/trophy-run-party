public enum BoardTileType { Normal, CoinPlus, CoinMinus, Trap = 4, Event, TrophyAltar, Start, Graveyard, Mystery, Heal, Lucky, BadLuck, Chance, Battle, Bank, Duel, Ally, Warp, Lava, Broadside }

public sealed class BoardTile : Component
{
    [Property] public Model CustomTileModel { get; set; }
    [Property] public Material TileMaterial { get; set; }
    [Property] public ModelRenderer Surface { get; set; }

    protected override void OnStart()
    {
        if ( !Surface.IsValid() ) return;
        if ( CustomTileModel != null )
        {
            Surface.Model = CustomTileModel;
            Surface.LocalScale = new Vector3(99,99,16) / CustomTileModel.Bounds.Size;
        }
        if ( TileMaterial != null ) Surface.MaterialOverride = TileMaterial;
    }

    [Property] public int TileId { get; set; }
    [Property] public BoardTileType Type { get; set; }
    [Property] public List<BoardTile> NextTiles { get; set; } = new();


    public BoardTileType Kind(int altar) => Type==BoardTileType.TrophyAltar && TileId!=altar
        ? BoardTileType.CoinPlus : Type;

    public string Resolve(PartyPlayerState player, BoardGameManager match)
    {
        int amount=match.SpaceValue;
        switch(Type)
        {
            case BoardTileType.TrophyAltar:
            case BoardTileType.CoinPlus:
                player.Coins+=amount;
                match.PlayCue("coin");
                return $"+{amount} coins";
            case BoardTileType.CoinMinus:
            case BoardTileType.BadLuck:
                int loss=System.Math.Min(player.Coins,Type==BoardTileType.BadLuck ? 10 : amount);
                player.Coins-=loss;
                match.PlayCue(Type==BoardTileType.BadLuck ? "curse" : "loss");
                return $"{(Type==BoardTileType.BadLuck?"Curse":"Red space")} • -{loss} coins";
            case BoardTileType.Mystery:
                if(player.Inventory.Full) return "Inventory full";
                match.PlayCue("item");
                return player.GiveItem(match.Players.Count()==1);
            case BoardTileType.Ally:
                player.Coins+=8;
                match.PlayCue("coin");
                return "Crew bonus • +8 coins";
            case BoardTileType.Event: return match.ShiftTrophy();
            case BoardTileType.Warp: return match.Warp(player);
            default: return "Safe landing";
        }
    }
}
