using System;

public static class BoardSpaces
{
    public static BoardTileType At(int i) => i switch
    {
        0 => BoardTileType.Start, BoardBuilder.Graveyard => BoardTileType.Graveyard,
        14 or 17 => BoardTileType.Lava,
        42 or 53 => BoardTileType.Broadside,
        18 or 37 => BoardTileType.TrophyAltar,
        2 or 7 or 15 or 20 or 24 or 34 or 39 or 46 or 52 => BoardTileType.Mystery,
        5 or 13 or 22 or 27 or 36 or 43 or 56 => BoardTileType.CoinMinus,
        3 or 28 or 41 or 55 => BoardTileType.Event,
        6 or 25 or 45 or 54 => BoardTileType.Lucky,
        9 or 35 or 49 => BoardTileType.BadLuck,
        16 or 33 => BoardTileType.Chance,
        10 or 29 => BoardTileType.Battle,
        8 or 26 or 44 => BoardTileType.Bank,
        21 or 51 => BoardTileType.Duel,
        12 or 30 or 40 => BoardTileType.Ally,
        32 or 48 => BoardTileType.Warp,
        _ => BoardTileType.CoinPlus
    };

    public static (string Color, string Label, string Effect) Sign(BoardTileType type,int value) => type switch
    {
        BoardTileType.Lava => ("#ff7123",$"-{BoardGameManager.LavaDamage} HP","Volcano eruption"),
        BoardTileType.Broadside => ("#e99b5b",$"-{BoardGameManager.ShipDamage} HP","Ship cannon"),
        BoardTileType.Start => ("#ffba34","START","Start of the route"),
        BoardTileType.Graveyard => ("#8886a1","RIP","Respawn here at full health"),
        BoardTileType.CoinMinus => ("#ff263b",$"-{value}",$"Lose {value} coins"),
        BoardTileType.Mystery => ("#25e3ef","ITEM","Get a free random item"),
        BoardTileType.TrophyAltar => ("#21c8b7","CUP",$"Buy a Kraken Cup for {BoardGameManager.TrophyCost} coins"),
        BoardTileType.Event => ("#13dc59","?","The tide moves the Kraken Cup"),
        BoardTileType.Lucky => ("#aafa32","LUCK","Spin for coins or an item"),
        BoardTileType.BadLuck => ("#641248","CURSE","Lose up to 10 coins"),
        BoardTileType.Chance => ("#ff65c0","SWAP","Two players swap coins or trophies"),
        BoardTileType.Battle => ("#ff7725","VS","All play for up to 5 coins each"),
        BoardTileType.Bank => ("#faac40","BANK","Pass to pay 3 • Land to collect"),
        BoardTileType.Duel => ("#8a39de","DUEL","Challenge a rival for up to 5 coins"),
        BoardTileType.Ally => ("#70ffc2","ALLY","A crewmate gives you 8 coins"),
        BoardTileType.Warp => ("#5f4bc9","WARP","Move to another player"),
        _ => ("#1482ff",$"+{value}",$"Gain {value} coins")
    };

    public static string Icon(BoardTileType kind,int value)
    {
        if(kind==BoardTileType.TrophyAltar) return "ui/items/kraken.png";
        string name=kind switch
        {
            BoardTileType.CoinPlus=>$"gain{value}", BoardTileType.CoinMinus=>$"loss{value}",
            BoardTileType.Mystery=>"gift", BoardTileType.Event=>"event",
            BoardTileType.Lucky=>"lucky", BoardTileType.BadLuck=>"curse",
            BoardTileType.Chance=>"swap", BoardTileType.Battle=>"battle",
            BoardTileType.Bank=>"bank", BoardTileType.Duel=>"duel",
            BoardTileType.Ally=>"ally", BoardTileType.Warp=>"warp",
            BoardTileType.Start=>"start",
            BoardTileType.Graveyard=>"grave", _=>null
        };
        return name==null ? null : $"ui/spaces/{name}.png";
    }

    public static void Paint(BoardTile tile, int value, int altar)
    {
        var kind=tile.Kind(altar);
        var sign=Sign(kind,value);
        var text=tile.GameObject.GetComponentInChildren<TextRenderer>();
        if(!tile.Surface.IsValid() || !text.IsValid()) return;
        tile.Surface.Tint=Color.Parse(sign.Color).Value;
        var path=Icon(kind,value);
        var mark=text.GameObject;
        var sprite=mark.GetComponent<SpriteRenderer>();
        if(path!=null)
        {
            var icon=ResourceLibrary.Get<Sprite>(path.Replace(".png",".sprite"));
            if(icon!=null)
            {
                sprite ??= mark.AddComponent<SpriteRenderer>();
                sprite.Billboard=SpriteRenderer.BillboardMode.None;
                sprite.Lighting=false;
                bool coin=kind is BoardTileType.CoinPlus or BoardTileType.CoinMinus;
                sprite.Color=coin ? new Color(3.2f,3.2f,3.2f) : Color.White;
                sprite.Shadows=false;
                sprite.DepthFeather=0;
                sprite.Size=coin ? new Vector2(98,98) : kind==BoardTileType.TrophyAltar ? new Vector2(94,94) : new Vector2(76,76);
                sprite.FlipHorizontal=true;
                sprite.Sprite=icon;
                sprite.Enabled=true;
                text.Text="";
                return;
            }
        }
        if(sprite.IsValid()) sprite.Enabled=false;
        text.Text=sign.Label;
        text.FontSize=64;
        text.FontWeight=900;
        text.Scale=sign.Label.Length switch { 1=>.86f, 2=>.72f, 3=>.49f, 4=>.39f, _=>.32f };
        text.Color=tile.Type is BoardTileType.BadLuck or BoardTileType.Duel or BoardTileType.Warp
            ? Color.White : Color.Parse("#07132b").Value;
    }
}

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int Bank { get; private set; }
    public int SpaceValue => Round>0 && TotalRounds-Round<5 ? 6 : 3;
    public string TrophyLocation => Altar==18 ? "The Falls" : "Sunset Beach";
    public string Preview(BoardTile tile)
    {
        var sign=BoardSpaces.Sign(tile.Kind(Altar),SpaceValue);
        return $"{sign.Label}   ·   {sign.Effect}";
    }

    [Sync(SyncFlags.FromHost)] public int PreviousAltar { get; private set; }
    public const float CupLanding=2.85f;
    string ShiftTrophy()
    {
        PreviousAltar=Altar;
        MoveTrophy();
        PlayCue("tide");
        PlayCue("chest",CupLanding);
        return $"High tide! Kraken Cup moved to {TrophyLocation}";
    }

    public string Warp(PartyPlayerState player)
    {
        var targets=Players.Where(p=>p.CurrentTileIndex!=player.CurrentTileIndex).ToArray();
        if(targets.Length==0) return "Warp blocked • No other location";
        var target=targets[Game.Random.Int(0,targets.Length-1)];
        player.CurrentTileIndex=target.CurrentTileIndex;
        CollectCoins(player);
        PlayCue("warp");
        return $"Warped to {target.DisplayName}";
    }

    public bool LuckySpin => Tiles[Destination].Type==BoardTileType.Lucky;
    static readonly string[] Rewards={"+5 coins","+10 coins","Free item","+15 coins"};
    public string SpinLabel(int index) => LuckySpin
        ? (index==2 && CurrentPlayer.Inventory.Full ? "+8 coins" : Rewards[index%4])
        : index%2==0 ? "Swap coins" : "Swap trophies";
    [Sync(SyncFlags.FromHost)] public int SpinStop { get; private set; }
    public int SpinIndex
    {
        get
        {
            float t=Math.Clamp(Elapsed/2.2f,0,1);
            return (int)(SpinStop*t*(2-t)+.001f);
        }
    }

    void FinishSpin()
    {
        var p=CurrentPlayer;
        if(LuckySpin)
        {
            if(SpinStop%4==2 && !p.Inventory.Full)
            {
                Result=p.GiveItem(Players.Count()==1);
                AcquiredItem=p.Inventory.Last;
                PlayCue("item");
            }
            else
            {
                int amount=(SpinStop%4) switch {0=>5,1=>10,2=>8,_=>15};
                p.Coins+=amount;
                PlayCue("payout");
                Result=$"Lucky! +{amount} coins";
            }
        }
        else
        {
            var pair=Players.OrderBy(_=>Game.Random.Float(0,1)).Take(2).ToArray();
            if(pair.Length<2) Result="Swap needs two players";
            else
            {
                var a=pair[0]; var b=pair[1];
                if(SpinStop%2==0) (a.Coins,b.Coins)=(b.Coins,a.Coins);
                else (a.Trophies,b.Trophies)=(b.Trophies,a.Trophies);
                Result=$"{a.DisplayName} and {b.DisplayName} swapped {(SpinStop%2==0?"coins":"trophies")}";
                PlayCue("swap");
            }
        }
        Enter(TurnPhase.ResolvingTile);
    }
}
