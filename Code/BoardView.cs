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
    internal static readonly Vector3 ArenaCenter = new(16000,0,500);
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
        return match.BoardFeet(p,index);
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
        if(match.InArena && !OnPodium && match.Challenge.GameMode is RivalGame game)
        {
            if(game.Mode==RivalMode.Hurdles) SelectGrappleClip(player,ref clip,ref age);

            if((game.Mode is RivalMode.Snowball or RivalMode.Fuse) && player.ActedAt>0 && Time.Now-player.ActedAt<.5f)
            {
                clip="shove";
                age=Time.Now-player.ActedAt;
            }
            if(game.Mode==RivalMode.Gates) clip="glide";
            if(game.Mode==RivalMode.Barrage) clip="drive";
            if(game.Mode==RivalMode.Fuse && match.Constricting && player.Seat==match.Carrier)
            {
                clip="struggle";
                age=Time.Now-match.SqueezeStart;
            }
            else if(player.StunnedUntil>Time.Now)
            {
                clip=game.Mode==RivalMode.Hill?"fall":"recoil";
                age=(game.Mode==RivalMode.Hill?RivalGame.FallSeconds:game.Mode==RivalMode.Crown?1.5f:1f)+Time.Now-player.StunnedUntil;
            }
            else if(player.ActedAt>0 && Time.Now-player.ActedAt<.5f && game.Mode is RivalMode.Hill or RivalMode.Crown or RivalMode.Ink or RivalMode.Pearl)
            {
                clip=game.Mode is RivalMode.Hill or RivalMode.Crown?"shove":"grab";
                age=Time.Now-player.ActedAt;
            }
        }
        if(Striking && player.Seat==match.VictimSeat && HitAge>=0 && HitAge<1.22f)
        {
            clip="fall";
            age=HitAge;
        }
        var sequence = pawn.Sequence;
        // Scrub the bent-knee portion of the rig's landing clip in either direction.
        if(match.SnowView && player.SnowDuck>0 && sequence.SequenceNames.Contains("land"))
        {
            if(sequence.Name!="land") sequence.Name="land";
            sequence.Looping=false;
            sequence.PlaybackRate=0;
            sequence.TimeNormalized=.19f*RivalGame.DuckAmount(player);
            return;
        }
        if(sequence.Name!=clip && !sequence.SequenceNames.Contains(clip)) clip="idle";
        // Changing models can preserve the previous clip name but clear its playback.
        bool restart=clip is "grab" or "recoil" or "fall" && age<sequence.TimeNormalized*sequence.Duration-.08f;
        if ((sequence.Name != clip || sequence.Duration <= 0 || restart) && sequence.SequenceNames.Contains(clip))
        {
            sequence.Name = clip;
            sequence.Looping = clip is "idle" or "walk" or "victory" or "drive" or "glide" or "reach_ready" or "grapple" or "struggle";
            sequence.Blending = true;
            var duration = clip switch {
                "victory" when phase==TurnPhase.TrophyReward => 1.53f,
                "lift" when phase==TurnPhase.TrophyReward => 1.85f,
                "reach" => ReachTime,
                "walk" => match.InArena ? .42f : BoardGameManager.StepDuration / 2,
                "fall" => Striking ? 1.22f : RivalGame.FallSeconds,
                "roll" => 1.42f,
                _ => MathF.Max(.01f,sequence.Duration)
            };
            // Keep playback running so the engine advances its skeletal blend.
            sequence.PlaybackRate = sequence.Duration / duration;
            sequence.TimeNormalized = clip is "idle" or "walk" or "drive" or "glide" ? 0f : Math.Clamp(age / duration, 0, 1);
        }
        if(clip=="struggle") sequence.PlaybackRate=1f+player.Struggle*.72f;
    }

    protected override void OnUpdate()
    {
        Mouse.Visibility = match.SnowLook || match.JettyLook || match.KartLook ? MouseVisibility.Hidden : MouseVisibility.Visible;
        int visibleTrophy=match.Phase==TurnPhase.TrophyReward ? match.Destination : match.Altar;
        if(paintedTrophy!=visibleTrophy || paintedValue!=match.SpaceValue)
        {
            paintedTrophy=visibleTrophy;
            paintedValue=match.SpaceValue;
            foreach(var tile in match.Tiles) BoardSpaces.Paint(tile,paintedValue,paintedTrophy);
        }
        bool inArena=match.InArena;
        UpdateKartView();
        UpdateKartAudio();
        UpdateBoardFeedback();
        UpdateArena();
        foreach(var light in lights) light.Enabled=false;
        if (match.Aiming || Striking || match.Phase==TurnPhase.HighTide || inArena || match.Ceremony || match.Phase==TurnPhase.TrophyReward) FreePan=false;
        else if ( Input.Keyboard.Pressed("tab") )
        {
            FreePan = !FreePan;
            if(FreePan) focus=Vector3.Up*60;
        }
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
            bool submerged=match.Challenge.GameMode is RivalGame { Mode:RivalMode.Broadside }
                && p.Hull==0 && Time.Now-p.SinkStarted>1.52f;
            pawn.Enabled = visible && !(match.SnowView && p==match.LocalPlayer) && !(inArena && !OnPodium && (p.Eliminated || submerged));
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
            if(Striking && (p.IsTurnActive || p.Seat==match.VictimSeat)) size=70;
            if(walking) size += (SizeAt(match.Destination)-size)*progress;
            if(OnPodium) size=106;
            else if(inArena) size=match.ActionMode ? 77 : 115;
            if(inArena && !OnPodium && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Barrage })size=58*KartMotion.Scale;
            if(match.SnowView) size=RivalGame.SnowHeight;
            float scale = size / MathF.Max(model.Bounds.Size.z, model.Bounds.Size.y);
            float duck=match.SnowView ? RivalGame.DuckAmount(p) : 0;
            pawn.WorldScale = new Vector3(1,1,1-.39f*duck)*scale;
            bool action=inArena && !OnPodium && match.ActionMode;
            var facing=Rotation.From(-26,p.IsTurnActive ? boardYaw : 180,0);
            if(action && p.Facing.Length>.01f) facing=Rotation.LookAt(p.Facing)*Rotation.FromPitch(-12);
            else if(walking)
            {
                var delta=Spot(p,match.Destination)-Spot(p,p.CurrentTileIndex);
                facing=Rotation.LookAt(delta.WithZ(0).Normal)*Rotation.FromPitch(-12);
            }
            if(match.SnowView) facing=Rotation.LookAt(p.Facing)*Rotation.FromPitch(9*duck);
            if(action && match.Challenge.GameMode is RivalGame ride && ride.Race)
                facing=RideRotation(ride.Mode,p);
            pawn.WorldRotation=action && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Barrage }
                ? facing : Rotation.Slerp(pawn.WorldRotation,facing,1-MathF.Exp(-Time.Delta*16));
            if(action && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Hill or RivalMode.Crown } &&
                (p.StunnedUntil>Time.Now || p.ActedAt>0 && Time.Now-p.ActedAt<.33f))pawn.WorldRotation=facing;
            var pos = Spot(p,p.CurrentTileIndex);
            if(Striking && (p.IsTurnActive || p.Seat==match.VictimSeat)) pos=StrikeFeet(p);
            if (walking) pos = Vector3.Lerp(pos,Spot(p,match.Destination),progress);
            if(inArena && match.ActionMode) pos=ArenaCenter+p.ArenaPosition+Vector3.Up*4;
            else if(inArena)
            {
                int lane=match.Players.Count(x=>x.Seat<p.Seat);
                float y=(.5f*(match.Players.Count()-1)-lane)*151;
                const float step=12f;
                pos=ArenaCenter+new Vector3(-125+p.Points*step,y,4);
            }
            if(OnPodium) pos=Stage(p,pedestal,pawn);
            float jumpHeight=action ? p.JumpHeight : 0;
            if(action && match.Challenge.GameMode is RivalGame rival)
            {
                if(rival.Race) pos=ArenaCenter+RivalGame.World(rival.Mode,RacePosition(p));
                if(rival.Mode==RivalMode.Broadside)
                {
                    var (center,tilt)=ShipPose(p);
                    pos=ArenaCenter+center+tilt.Up*40;
                    pawn.WorldRotation=tilt*Rotation.FromPitch(-12);
                }
                jumpHeight+=rival.Mode switch{RivalMode.Gates=>8,RivalMode.Barrage=>25*KartMotion.Scale,_=>0};
            }
            if(grabLanes.TryGetValue(p.Seat,out var grab))
                jumpHeight+=AnimateGrab(grab,p,pawn,pos);
            pawn.WorldPosition = pos + Vector3.Up*((OnPodium ? 0 : 1) + jumpHeight - model.Bounds.Mins.z*pawn.WorldScale.z)
                + pawn.WorldRotation.Forward.WithZ(0)*size*(action ? .07f : .14f);
            if(match.Constricting && p.Seat==match.Carrier)
            {
                float t=Smooth((Time.Now-match.SqueezeStart)/RivalGame.SqueezeTime);
                pawn.WorldScale*=new Vector3(1-.17f*t,1-.17f*t,1+.06f*t);
                pawn.WorldRotation=facing*Rotation.FromRoll(MathF.Sin(Time.Now*27)*(4+6*t));
                pawn.WorldPosition+=Vector3.Up*10*t;
            }
            if (Striking) StrikePose(p,pawn,pos);
            else if (p.IsTurnActive && !inArena && !match.Ceremony)
                ReactOnBoard(pawn, pos);
            if(action && p.Falling)
                pawn.WorldRotation=facing*Rotation.FromRoll(Math.Clamp(-p.ArenaPosition.z*.35f,0,62));
            if ( p.IsTurnActive ) target = pos;
        }
        UpdateGrappleContacts();
        var ease = 1 - MathF.Exp(-Time.Delta*6);
        if (showingArena && !inArena) { focus=target; distance=675; }
        showingArena=inArena;
        float zoom=match.CurrentPlayer == null || FreePan ? 3490 : 675;
        if(match.Phase==TurnPhase.HighTide)
        {
            FrameTide(ref target,ref zoom);
            // Keep the Cup centered during its fast crossing and drop.
            if(match.Elapsed>.65f) ease=1;
        }
        if(Striking) FrameStrike(ref target,ref zoom);
        if ( FreePan )
        {
            focus += Input.AnalogMove * (Time.Delta*560);
            focus = focus.Clamp( -1750, 1750 ).WithZ(0);
        }
        else focus = Vector3.Lerp( focus, target, ease );
        distance += (zoom-distance)*ease;
        var rotation = Rotation.From(55,0,0);
        ViewCamera.WorldRotation = rotation;
        ViewCamera.WorldPosition = focus - rotation.Forward * distance;

        if (inArena)
        {
            ViewCamera.WorldRotation=Rotation.From(match.ActionMode?64:40,0,0);
            float range=match.Survival?1480:1190;
            ViewCamera.WorldPosition=ArenaCenter+Vector3.Up*65-ViewCamera.WorldRotation.Forward*range;
        }
        if(match.Aiming) AimCamera();
        RivalScene();
        ShowFinale();
        UpdateItems();
        if(match.Phase==TurnPhase.TrophyReward && match.CurrentPlayer!=null)
            CelebrateTrophy(target,pawns[match.CurrentPlayer.Seat]);
        if(match.Phase==TurnPhase.HighTide) ShowTide();
        else tideLanded=false;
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
