using System;

public sealed partial class BoardGameManager
{
    internal static bool RequiresAim(CoveItem item) => item is CoveItem.Sniper or CoveItem.Shotgun
        or CoveItem.Cannonball or CoveItem.BoxingGlove;
    internal CoveItem AimItem { get; private set; }
    internal bool Aiming => AimItem!=CoveItem.None && !MenuOpen && MyTurn && Phase==TurnPhase.WaitingForRoll && !UsedItem;
    int aimSlot;
    internal float AimStarted {get; private set;}
    [Sync(SyncFlags.FromHost)] public Vector3 MissPoint {get; private set;}

    internal void BeginAim(int slot,CoveItem item)
    {
        AimItem=item;
        aimSlot=slot;
        AimStarted=Time.Now;
    }

    internal void CancelAim() => AimItem=CoveItem.None;

    internal void Shoot(Vector3 point)
    {
        FireWeapon(aimSlot,AimItem,point);
        CancelAim();
    }

    internal Vector3 BoardFeet(PartyPlayerState p,int tile) =>
        Tiles[tile].WorldPosition+Vector3.Up*4+Rotation.FromYaw(p.Seat*45).Forward*31;

    internal Vector3 AimCenter(PartyPlayerState p)
    {
        bool shared=Players.Any(q=>q!=p && q.CurrentTileIndex==p.CurrentTileIndex);
        return BoardFeet(p,p.CurrentTileIndex)+Vector3.Up*(shared ? 13 : 34);
    }

    // Only the impact point comes from the client. The host resolves range, hits and inventory.
    [Rpc.Host]
    public void FireWeapon(int slot,CoveItem weapon,Vector3 point)
    {
        var p=CurrentPlayer;
        if(Phase!=TurnPhase.WaitingForRoll || UsedItem || p==null || Rpc.Caller.Id!=p.PlayerId ||
            !RequiresAim(weapon) || p.Inventory[slot]!=weapon || !float.IsFinite(point.LengthSquared)) return;
        var origin=AimCenter(p);
        if((point-origin).Length>4000) return;
        float radius=weapon switch { CoveItem.Shotgun=>39, CoveItem.Cannonball=>33, _=>23 };
        var victim=Targets(weapon).Where(q=>(AimCenter(q)-point).Length<=radius)
            .OrderBy(q=>(AimCenter(q)-point).LengthSquared).FirstOrDefault();
        p.Inventory=p.Inventory.Remove(slot);
        p.ItemsUsed++;
        UsedItem=true;
        MissPoint=(point-origin).Length<3 ? origin+Vector3.Forward*50 : point;
        RollEffect=StartStrike(victim,weapon);
    }
}

public sealed partial class BoardView
{
    void AimCamera()
    {
        var low=match.AimCenter(match.CurrentPlayer);
        var high=low;
        foreach(var p in match.Targets(match.AimItem))
        {
            var c=match.AimCenter(p);
            low=new(MathF.Min(low.x,c.x),MathF.Min(low.y,c.y),MathF.Min(low.z,c.z));
            high=new(MathF.Max(high.x,c.x),MathF.Max(high.y,c.y),MathF.Max(high.z,c.z));
        }
        var span=high-low;
        float range=Math.Max(450,Math.Max(span.y+220,(span.x+span.z*.4f+185)*Screen.Aspect));
        ViewCamera.WorldRotation=Rotation.FromPitch(72);
        ViewCamera.WorldPosition=(low+high)*.5f-ViewCamera.WorldRotation.Forward*range;
    }

    void DrawAim()
    {
        var ray=ViewCamera.ScreenPixelToRay(Mouse.Position);
        var source=match.AimCenter(match.CurrentPlayer);
        var point=ray.Position+ray.Forward*((source.z-ray.Position.z)/ray.Forward.z);
        float nearest=float.MaxValue;
        foreach(var p in match.Targets(match.AimItem))
        {
            var c=match.AimCenter(p);
            var cursor=ray.Position+ray.Forward*Vector3.Dot(c-ray.Position,ray.Forward);
            float error=(cursor-c).Length;
            if(error<nearest){nearest=error;point=cursor;}
            for(int i=0;i<12;i++)
                PlaceWorld(board.Pad,c+ViewCamera.WorldRotation*Rotation.FromRoll(i*30).Up*32,
                    new Color(2,.4f,.12f),Vector3.One*4/board.Pad.Bounds.Size);
        }
        var dir=(point-source).WithZ(0);
        if(dir.Length>1 && pawns.TryGetValue(match.CurrentPlayer.Seat,out var pawn))
            pawn.WorldRotation=Rotation.LookAt(dir.Normal)*Rotation.FromPitch(12);
        var gold=new Color(2,1.55f,.15f);
        for(int i=1;i<16;i++)
            PlaceWorld(board.Pad,Vector3.Lerp(source,point,i/16f),gold,Vector3.One*4/board.Pad.Bounds.Size);
        for(int i=0;i<4;i++)
        {
            var r=ViewCamera.WorldRotation*Rotation.FromRoll(i*90);
            PlaceWorld(board.Deck,point+r.Up*12,gold,new Vector3(3,3,14)/board.Deck.Bounds.Size).WorldRotation=r;
        }
        if(Input.Pressed("Attack2") || Input.Keyboard.Pressed("q")) match.CancelAim();
        else if(Time.Now-match.AimStarted>.1f && Input.Pressed("Attack1")) match.Shoot(point);
    }
}
