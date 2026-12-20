using System;

public sealed partial class BoardView : Component
{
    [Property] public Model CustomDiceModel { get; set; }
    [Property] public Material DiceMaterial { get; set; }
    [Property] public CameraComponent ViewCamera { get; set; }
    public bool FreePan { get; private set; }
    BoardGameManager match;
    BoardBuilder board;
    readonly Dictionary<int,SkinnedModelRenderer> pawns = new();
    readonly Dictionary<int,ModelRenderer> bases = new();
    [Property] public Model CustomTrophyModel { get; set; }
    [Property] public Model CustomTrapModel { get; set; }
    ModelRenderer trophy, extraDie, arena;
    static readonly Vector3 ArenaCenter = new(16000,0,500);
    bool showingArena;
    float boardYaw=180;
    int paintedTrophy=-2, paintedValue;

    readonly Dictionary<int,ModelRenderer> traps = new();
    Model mineModel;
    ulong visibleMines;
    readonly List<ModelRenderer> sparks = new();
    Vector3 blastOrigin;
    float blastTime;

    ModelRenderer die;
    Vector3 focus;
    float distance = 3490;

    static GameObject Visual( string name ) => new GameObject(true,name) { NetworkMode = NetworkMode.Never };

    protected override void OnStart()
    {
        match = GetComponent<BoardGameManager>();
        board = GetComponent<BoardBuilder>();
        var material = Material.Load("materials/default/vertex_color.vmat");
        arena=Visual("Challenge pier").AddComponent<ModelRenderer>();
        arena.Model=new CoveMesh().Build(material,CoveMesh.Layer.Arena);
        arena.WorldPosition=ArenaCenter;
        arena.Enabled=false;
        trophy = Visual("Kraken Cup").AddComponent<ModelRenderer>();
        trophy.Model = CustomTrophyModel ?? Model.Load("models/trophies/kraken.vmdl");
        mineModel = CustomTrapModel ?? new CoveMesh().Build(material,CoveMesh.Layer.Mine);
        trophy.WorldScale=Vector3.One*TrophyScale;
        extraDie = Visual("Second die").AddComponent<ModelRenderer>();
        die = Visual("Die").AddComponent<ModelRenderer>();
        die.MaterialOverride = extraDie.MaterialOverride = DiceMaterial;
    }

    internal void Blast(Vector3 origin)
    {
        blastOrigin=origin;
        blastTime=Time.Now;
        if (sparks.Count!=0) return;
        for(int i=0;i<14;i++)
        {
            var spark=Visual("Mine sparks").AddComponent<ModelRenderer>();
            spark.Model=board.Pad;
            spark.Tint=i%2==0 ? Color.Yellow : new Color(1,.17f,.025f);
            sparks.Add(spark);
        }
    }

    void UpdateBlast()
    {
        float t=(Time.Now-blastTime)/.62f;
        for(int i=0;i<sparks.Count;i++)
        {
            var spark=sparks[i];
            if (t>=1) { spark.Enabled=false; continue; }
            spark.Enabled=true;
            var direction=Rotation.FromYaw(137.5f*i)*Vector3.Forward;
            spark.WorldPosition=blastOrigin+direction*t*(75+i%3*26)+Vector3.Up*(t*(245+i%4*35)-245*t*t);
            spark.WorldScale=Vector3.One*((1-t)*.27f);
        }
    }

    float TrophyScale => 62f/MathF.Max(1f,trophy.Model.Bounds.Size.z);

    void UpdateItems()
    {
        bool inMatch = match.Phase != TurnPhase.WaitingForPlayers;
        trophy.Enabled = inMatch && match.Altar >= 0;
        if (trophy.Enabled && match.Phase!=TurnPhase.TrophyReward)
        {
            trophy.WorldScale=Vector3.One*TrophyScale;
            float clearance=match.Phase==TurnPhase.AtChest ? 76*Smooth(match.Elapsed/.36f) : 0;
            trophy.WorldPosition=match.Tiles[match.Altar].WorldPosition + Vector3.Up*(108 + MathF.Sin(Time.Now*3)*6)
                + Rotation.FromPitch(55).Up*clearance;
            trophy.WorldRotation=Rotation.FromPitch(45)*Rotation.FromYaw(180+24*MathF.Sin(Time.Now*2));
        }
        ulong mask=inMatch ? match.Mines : 0;
        if (mask==visibleMines) return;
        foreach(var tile in match.Tiles)
        {
            int id=tile.TileId;
            if ((mask & (1UL<<id))==0)
            {
                if(traps.Remove(id,out var old))
                {
                    if (inMatch) Blast(old.WorldPosition);
                    old.GameObject.Destroy();
                }
                continue;
            }
            if(traps.ContainsKey(id)) continue;
            var trap=Visual("Landmine").AddComponent<ModelRenderer>();
            trap.Model=mineModel;
            if(CustomTrapModel!=null) trap.WorldScale=Vector3.One*15/mineModel.Bounds.Size.z;
            trap.WorldPosition=tile.WorldPosition+Vector3.Up*4;
            traps.Add(id,trap);
        }
        visibleMines=mask;
    }

    Vector3 Spot( PartyPlayerState p, int index )
    {
        var offset = Rotation.FromYaw( p.Seat * 45 ) * Vector3.Forward * 31;
        return match.Tiles[index].WorldPosition + Vector3.Up*4 + offset;
    }

    void Animate(SkinnedModelRenderer pawn, PartyPlayerState player)
    {
        var phase = player.IsTurnActive ? match.Phase : TurnPhase.WaitingForPlayers;
        if(match.InArena && !OnPodium && match.ActionMode && player.Running && match.Challenge.GameMode is not RivalGame { Mode:RivalMode.Gates }) phase=TurnPhase.Moving;
        var clip = phase switch
        {
            TurnPhase.Rolling => "roll",
            TurnPhase.Moving => "walk",
            _ => "idle"
        };
        float age=match.Elapsed;
        if(phase==TurnPhase.TrophyReward)
        {
            clip=age<1.38f ? "lift" : "victory";
            if(clip=="victory") age-=1.38f;
        }
        else if(OnPodium && IsChampion(player) && age>=.52f)
        {
            clip="victory";
            age-=.52f;
        }
        else if(grabLanes.TryGetValue(player.Seat,out var lane) && Time.Now-lane.Start<.7f)
        {
            clip=lane.Delta>=0 ? "grab" : "recoil";
            age=Time.Now-lane.Start;
        }
        else if(player==observed && phase is not (TurnPhase.Rolling or TurnPhase.Moving))
        {
            if(Time.Now-reactedAt < (prizeIcon!=null ? 1.4f : .8f))
            {
                clip=recoil ? "recoil" : prizeIcon!=null ? "lift" : "grab";
                age=Time.Now-reactedAt;
            }
            else if(stopped && Time.Now-landedAt<.5f)
            {
                clip="land";
                age=Time.Now-landedAt;
            }
        }
        var sequence = pawn.Sequence;
        if(sequence.Name!=clip && !sequence.SequenceNames.Contains(clip)) clip="idle";
        // Changing models can preserve the previous clip name but clear its playback.
        bool restart=clip is "grab" or "recoil" && age<sequence.TimeNormalized*sequence.Duration-.08f;
        if ((sequence.Name != clip || sequence.Duration <= 0 || restart) && sequence.SequenceNames.Contains(clip))
        {
            sequence.Name = clip;
            sequence.Looping = clip is "idle" or "walk" or "victory";
            sequence.Blending = true;
            var duration = clip switch {
                "victory" when phase==TurnPhase.TrophyReward => 1.53f,
                "lift" when phase==TurnPhase.TrophyReward => 1.85f,
                "walk" => match.InArena ? .42f : BoardGameManager.StepDuration / 2,
                "roll" => 1.42f,
                _ => MathF.Max(.01f,sequence.Duration)
            };
            // Keep playback running so the engine advances its skeletal blend.
            sequence.PlaybackRate = sequence.Duration / duration;
            sequence.TimeNormalized = clip is "idle" or "walk" ? 0f : Math.Clamp(age / duration, 0, 1);
        }
    }

    protected override void OnUpdate()
    {
        Mouse.Visibility = MouseVisibility.Visible;
        int visibleTrophy=match.Phase==TurnPhase.TrophyReward ? match.Destination : match.Altar;
        if(paintedTrophy!=visibleTrophy || paintedValue!=match.SpaceValue)
        {
            paintedTrophy=visibleTrophy;
            paintedValue=match.SpaceValue;
            foreach(var tile in match.Tiles) BoardSpaces.Paint(tile,paintedValue,paintedTrophy);
        }
        bool inArena=match.InArena;
        UpdateBoardFeedback();
        UpdateArena();
        foreach(var light in lights) light.Enabled=false;
        if (inArena || match.Ceremony || match.Phase==TurnPhase.TrophyReward) FreePan=false;
        else if ( Input.Keyboard.Pressed("tab") ) FreePan = !FreePan;
        if(!inArena && match.MyTurn && match.Phase==TurnPhase.WaitingForRoll)
            boardYaw+=Time.Delta*220*((Input.Keyboard.Down("left")?1:0)-(Input.Keyboard.Down("right")?1:0));
        else boardYaw=180;
        var target = match.CurrentPlayer == null ? new Vector3(-94,616,60) : Vector3.Zero;
        foreach ( var p in match.Seats )
        {
            bool visible=p.Occupied || (inArena && !OnPodium && match.DummySeat==p.Seat);
            if ( !pawns.TryGetValue(p.Seat,out var pawn) )
            {
                if ( !visible ) continue;
                pawn = Visual($"Player {p.Seat+1}").AddComponent<SkinnedModelRenderer>();
                pawn.UseAnimGraph = false;
                pawn.MaterialOverride = p.PawnMaterial;
                var marker = Visual($"Base {p.Seat+1}").AddComponent<ModelRenderer>();
                marker.Model = board.Pad;
                bases.Add(p.Seat,marker);
                pawns.Add(p.Seat,pawn);
            }
            var pedestal = bases[p.Seat];
            pawn.Enabled = visible && !(inArena && !OnPodium && p.Eliminated);
            pedestal.Enabled=pawn.Enabled && OnPodium;
            if ( !pawn.Enabled ) continue;
            var model = p.CustomPawnModel ?? board.CharacterModel(p.Character);
            if (pawn.Model != model) pawn.Model = model;
            Animate(pawn,p);
            bool walking=p.IsTurnActive && match.Phase==TurnPhase.Moving;
            float progress=walking ? Math.Clamp(match.Elapsed / BoardGameManager.StepDuration,0,1) : 0;
            float SizeAt(int tile) => match.Players.Any(other => other != p && other.CurrentTileIndex == tile)
                ? (p.IsTurnActive ? 48 : 25) : 78;
            float size=SizeAt(p.CurrentTileIndex);
            if(walking) size += (SizeAt(match.Destination)-size)*progress;
            if(OnPodium) size=106;
            else if(inArena) size=match.ActionMode ? 77 : 115;
            float scale = size / MathF.Max(model.Bounds.Size.z, model.Bounds.Size.y);
            pawn.WorldScale = Vector3.One * scale;
            bool action=inArena && !OnPodium && match.ActionMode;
            var facing=Rotation.From(-26,p.IsTurnActive ? boardYaw : 180,0);
            if(action && p.Facing.Length>.01f) facing=Rotation.LookAt(p.Facing)*Rotation.FromPitch(-12);
            else if(walking)
            {
                var delta=Spot(p,match.Destination)-Spot(p,p.CurrentTileIndex);
                facing=Rotation.LookAt(delta.WithZ(0).Normal)*Rotation.FromPitch(-12);
            }
            if(action && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Gates })
                facing=Rotation.From(-6,35+p.Facing.y*22,-p.Facing.y*16);
            pawn.WorldRotation=Rotation.Slerp(pawn.WorldRotation,facing,1-MathF.Exp(-Time.Delta*16));
            var pos = Spot(p,p.CurrentTileIndex);
            if (walking) pos = Vector3.Lerp(pos,Spot(p,match.Destination),progress);
            if(inArena && match.ActionMode) pos=ArenaCenter+p.ArenaPosition+Vector3.Up*4;
            else if(inArena)
            {
                int lane=match.Players.Count(x=>x.Seat<p.Seat);
                float y=(.5f*(match.Players.Count()-1)-lane)*151;
                float step=match.Challenge.GameMode is FuseWatch race ? 12f/race.FirstValue : 12f;
                pos=ArenaCenter+new Vector3(-125+p.Points*step,y,4);
            }
            if(OnPodium) pos=Stage(p,pedestal,pawn);
            float jumpHeight=action ? p.JumpHeight : 0;
            if(action && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Gates }) jumpHeight+=6;
            if(grabLanes.TryGetValue(p.Seat,out var grab))
                jumpHeight+=AnimateGrab(grab,p,pawn,pos);
            pawn.WorldPosition = pos + Vector3.Up*((OnPodium ? 0 : 1) + jumpHeight - model.Bounds.Mins.z*scale)
                + pawn.WorldRotation.Forward.WithZ(0)*size*(action ? .07f : .14f);
            if (p.IsTurnActive && !inArena && !match.Ceremony)
                ReactOnBoard(pawn, pos);
            if(action && p.Falling)
                pawn.WorldRotation=facing*Rotation.FromRoll(Math.Clamp(-p.ArenaPosition.z*.35f,0,62));
            if ( p.IsTurnActive ) target = pos;
        }
        var ease = 1 - MathF.Exp(-Time.Delta*6);
        if (showingArena && !inArena) { focus=target; distance=675; }
        showingArena=inArena;
        if ( FreePan )
        {
            focus += Input.AnalogMove * (Time.Delta*560);
            focus = focus.Clamp( -1750, 1750 ).WithZ(0);
        }
        else focus = Vector3.Lerp( focus, target, ease );
        distance += ((match.CurrentPlayer == null || FreePan ? 3490 : 675)-distance)*ease;
        var rotation = Rotation.From(55,0,0);
        ViewCamera.WorldRotation = rotation;
        ViewCamera.WorldPosition = focus - rotation.Forward * distance;

        if (inArena)
        {
            ViewCamera.WorldRotation=Rotation.From(match.ActionMode?64:40,0,0);
            float range=match.Survival?1480:1190;
            ViewCamera.WorldPosition=ArenaCenter+Vector3.Up*65-ViewCamera.WorldRotation.Forward*range;
        }
        RivalScene();
        ShowFinale();
        UpdateItems();
        if(match.Phase==TurnPhase.TrophyReward && match.CurrentPlayer!=null)
            CelebrateTrophy(target,pawns[match.CurrentPlayer.Seat]);
        UpdateBlast();
        extraDie.Enabled = match.Phase==TurnPhase.Rolling && match.SecondDie>0;
        die.Enabled = match.Phase == TurnPhase.Rolling;
        if ( !die.Enabled ) return;
        // Release as the arms swing up, then hold the final face before movement.
        var spin = Math.Clamp((match.Elapsed-BoardGameManager.TossStart)/BoardGameManager.TossTime,0,1);
        die.WorldPosition = target + Vector3.Up * (108 + 15*spin + MathF.Sin(spin*MathF.PI)*65);
        var doubleRoll=extraDie.Enabled;
        if (doubleRoll)
        {
            extraDie.WorldPosition=die.WorldPosition+rotation.Right*38;
            die.WorldPosition-=rotation.Right*38;
            ShowDie(extraDie,6,match.SecondDie,rotation,spin);
        }
        ShowDie(die,doubleRoll?6:8,match.Roll-match.SecondDie,rotation,spin);
    }

    [Property] public Model EightSides { get; set; } = Model.Load("models/dice/d8.vmdl");
    [Property] public Model SixSides { get; set; } = Model.Load("models/dice/d6.vmdl");
    // Normals follow the face order in Art/build_items.py after FBX axis conversion.
    static readonly Vector3[] EightNormals = {
        new(1,1,1),new(-1,1,1),new(-1,-1,1),new(1,-1,1),
        new(-1,1,-1),new(1,1,-1),new(1,-1,-1),new(-1,-1,-1)
    };
    static readonly Vector3[] SixNormals = {
        new(1,0,0),new(0,1,0),new(0,0,1),new(0,0,-1),new(0,-1,0),new(-1,0,0)
    };

    public static Rotation FaceRotation(int sides,int value)
    {
        var normals = sides==6 ? SixNormals : EightNormals;
        var normal=normals[Math.Clamp(value,1,sides)-1];
        var up=sides==6 && normal.z!=0 ? -Vector3.Forward : Vector3.Up;
        return Rotation.LookAt(-normal.Normal,up).Inverse;
    }

    void ShowDie(ModelRenderer mesh,int sides,int value,Rotation camera,float spin)
    {
        var model=sides==6 ? SixSides : CustomDiceModel ?? EightSides;
        if (mesh.Model!=model) mesh.Model=model;
        mesh.WorldScale=Vector3.One*((sides==6 ? 55 : 108)/model.Bounds.Size.z);
        var t=spin*spin*(3-2*spin);
        mesh.WorldRotation=camera*Rotation.From(360*t,360*t,360*t)*FaceRotation(sides,value);
    }
}
