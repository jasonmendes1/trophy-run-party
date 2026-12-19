using System;

public sealed partial class BoardView
{
    // One active turn. Snapshot replicated values so the host and spectators see the same cues.
    PartyPlayerState observed;
    int lastTile, lastCoins, lastTrophies, lastDamage;
    CoveItem lastItem;
    float landedAt = -10, reactedAt = -10;
    Vector3 impactPoint;
    Color impactColor;
    bool stopped, recoil;
    int coinCount;
    string prizeIcon;
    readonly List<ModelRenderer> ripples = new();
    readonly List<SpriteRenderer> pickups = new();
    readonly Dictionary<string,Sprite> pickupArt = new();

    void UpdateBoardFeedback()
    {
        var p = match.ChallengeVisible || match.Ceremony ? null : match.CurrentPlayer;
        if (p != observed || p == null)
        {
            observed = p;
            landedAt = reactedAt = -10;
            foreach (var sprite in pickups) sprite.Enabled = false;
            foreach (var dot in ripples) dot.Enabled = false;
            if (p == null) return;
        }
        else
        {
            if (lastTile != p.CurrentTileIndex)
            {
                landedAt = Time.Now;
                stopped = match.Phase != TurnPhase.Moving;
                var tile = match.Tiles[p.CurrentTileIndex];
                impactPoint = tile.WorldPosition + Vector3.Up * 6;
                impactColor = stopped ? Color.Parse(BoardSpaces.Sign(tile.Kind(match.Altar), match.SpaceValue).Color).Value
                    : p.ColorTint;
                if (ripples.Count == 0)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        var dot = Visual("Landing spray").AddComponent<ModelRenderer>();
                        dot.Model = board.Pad;
                        ripples.Add(dot);
                    }
                }
            }

            bool item = match.AcquiredItem != CoveItem.None && lastItem != match.AcquiredItem;
            bool gainedTrophy = p.Trophies > lastTrophies;
            bool hit = p.DamageTaken > lastDamage;
            int delta = p.Coins - lastCoins;
            if (match.Phase != TurnPhase.TrophyReward && (item || gainedTrophy || hit || delta != 0 || lastTrophies > p.Trophies))
            {
                reactedAt = Time.Now;
                recoil = !gainedTrophy && (hit || delta < 0 || lastTrophies > p.Trophies);
                prizeIcon = item ? match.AcquiredItem.ToString().ToLowerInvariant() : gainedTrophy ? "kraken" : null;
                coinCount = prizeIcon == null ? Math.Min(Math.Abs(delta), 8) : 0;
                foreach (var sprite in pickups) sprite.Enabled = false;
            }
        }
        lastTile = p.CurrentTileIndex;
        lastCoins = p.Coins;
        lastDamage = p.DamageTaken;
        lastTrophies = p.Trophies;
        lastItem = match.AcquiredItem;

        float t = (Time.Now - landedAt) / (stopped ? .59f : .34f);
        for (int i = 0; i < ripples.Count; i++)
        {
            var dot = ripples[i];
            dot.Enabled = t < 1 && (stopped || i % 2 == 0);
            if (!dot.Enabled) continue;
            var angle = Rotation.FromYaw(i * 22.5f + t * 24);
            float reach = stopped ? 55 : 24;
            dot.WorldRotation = angle;
            dot.WorldPosition = impactPoint + angle.Forward * (44 + reach*t*(2-t))
                + Vector3.Up * (MathF.Sin(MathF.PI*t) * (i%2 == 0 ? 9 : 23));
            dot.WorldScale = new Vector3(17,7,6) * ((1-t)/64);
            dot.Tint = i%2 == 0 ? impactColor : Color.White;
        }
    }

    SpriteRenderer Pickup(int index, string icon)
    {
        while (index >= pickups.Count)
        {
            var sprite = Visual("Board pickup").AddComponent<SpriteRenderer>();
            sprite.Enabled = false;
            sprite.Billboard = SpriteRenderer.BillboardMode.None;
            sprite.FlipHorizontal = true;
            sprite.Lighting = sprite.Shadows = false;
            sprite.DepthFeather = 0;
            pickups.Add(sprite);
        }
        if (!pickupArt.TryGetValue(icon, out var art))
        {
            art = Sprite.FromTexture(Texture.Load($"ui/items/{icon}.png"));
            pickupArt.Add(icon, art);
        }
        var result = pickups[index];
        if (result.Sprite != art) result.Sprite = art;
        result.Enabled = true;
        return result;
    }

    void ReactOnBoard(SkinnedModelRenderer pawn, ModelRenderer pedestal, Vector3 pos, float progress)
    {
        float age = Time.Now - reactedAt;
        float contact = MathF.Sin(MathF.PI * Math.Clamp((Time.Now-landedAt)/.19f,0,1));
        float bounce = MathF.Sin(MathF.PI * Math.Clamp((age-.12f)/.46f,0,1));
        float stretch = bounce * .1f - contact * .18f;
        pawn.WorldScale *= new Vector3(1-stretch*.5f,1-stretch*.5f,1+stretch);
        pedestal.WorldScale *= 1 + .2f*contact;
        pawn.WorldPosition += Vector3.Up * (MathF.Sin(progress*MathF.PI)*12 + bounce*(recoil ? 9 : 29));
        var camera = Rotation.FromPitch(55);
        if (recoil) pawn.WorldPosition += camera.Right * (MathF.Sin(age*39)*bounce*10);

        if (prizeIcon != null && age < 1.54f && match.Phase != TurnPhase.Rolling)
        {
            var prize = Pickup(0, prizeIcon);
            float rise = Math.Clamp(age/.42f,0,1);
            float drop = Math.Clamp((age-1.19f)/.35f,0,1);
            float lift = (rise*(2-rise) + .21f*MathF.Sin(rise*MathF.PI)) * (1-drop*drop);
            prize.WorldPosition = pos + Vector3.Up * 56 + camera.Up * (109*lift + MathF.Sin(age*8)*4)
                - camera.Forward * 48;
            prize.WorldRotation = camera * Rotation.From(0,0,(1-rise)*130 + MathF.Sin(age*8)*6);
            prize.Size = new Vector2(83,83) * MathF.Max(.01f,lift);
            return;
        }
        for (int i = 0; i < Math.Max(coinCount,pickups.Count); i++)
        {
            float t = (age-.08f-i*.068f)/.68f;
            if (i >= coinCount || t <= 0 || t >= 1)
            {
                if (i < pickups.Count) pickups[i].Enabled = false;
                continue;
            }
            var coin = Pickup(i,"coin");
            float arc = MathF.Sin(t*MathF.PI);
            float spread = recoil ? t : 1-t;
            float side = (i%2 == 0 ? 1 : -1)*(68+i*8);
            coin.WorldPosition = pos + Vector3.Up * (57+arc*104-spread*39) + camera.Right * (side*spread)
                - camera.Forward*39;
            coin.WorldRotation = camera * Rotation.From(0,0,side*t);
            coin.Size = new Vector2(10+19*MathF.Abs(MathF.Cos(t*8)),29) * MathF.Min(1,arc*4);
        }
    }
}
