using System;

public sealed partial class BoardView
{
    [Property] public Model CustomHexModel { get; set; }
    readonly Dictionary<CoveMesh.Layer,Model> arenaModels=new();
    readonly List<ModelRenderer> slabs=new();
    readonly Dictionary<int,(ModelRenderer Mesh,ModelRenderer Warning)> rain=new();
    ModelRenderer pit,platform;

    Model Asset(CoveMesh.Layer kind)
    {
        if(!arenaModels.TryGetValue(kind,out var model))
        {
            model=new CoveMesh().Build(Material.Load("materials/default/vertex_color.vmat"),kind);
            arenaModels[kind]=model;
        }
        return model;
    }
    ModelRenderer Prop(string name, Model model)
    {
        var mesh=Visual(name).AddComponent<ModelRenderer>();
        mesh.Model=model;
        mesh.WorldPosition=ArenaCenter;
        return mesh;
    }

    public void SplashAt(Vector3 offset) => Blast(ArenaCenter+offset);

    void UpdateArena()
    {
        UpdateGrabLanes();
        bool playing=match.InArena && match.Phase!=TurnPhase.ResultsScreen;
        bool lava=playing && match.Challenge.GameMode is LavaFloor;
        bool bumper=playing && match.Challenge.GameMode is BumperPlatforms;
        bool coins=playing && match.Challenge.GameMode is CoinRain;
        arena.Enabled=match.InArena && !lava && !bumper && !(playing && match.Challenge.GameMode is RivalGame or PowderPier);
        if(lava || bumper)
        {
            var model=Asset(lava?CoveMesh.Layer.Lava:CoveMesh.Layer.Void);
            pit??=Prop("Pit",model);
            if(pit.Model!=model) pit.Model=model;
        }
        if(pit!=null) pit.Enabled=lava || bumper;
        if(bumper)
        {
            platform??=Prop("Compass ring",Asset(CoveMesh.Layer.Platform));
            if(match.Phase is TurnPhase.ActiveMatch or TurnPhase.IntroCountdown)
            {
                float radius=BumperPlatforms.Radius(match.Phase==TurnPhase.ActiveMatch ? match.Elapsed : 0);
                platform.WorldScale=new Vector3(radius/400,radius/400,1);
            }
        }
        if(platform!=null) platform.Enabled=bumper;
        if(lava && slabs.Count==0)
        {
            var model=CustomHexModel ?? Asset(CoveMesh.Layer.Slab);
            for(int i=0;i<LavaFloor.Rows*LavaFloor.Columns;i++)
            {
                var slab=Prop("Lava platform",model);
                if(CustomHexModel!=null) slab.WorldScale=new Vector3(86,86,26)/model.Bounds.Size;
                slabs.Add(slab);
            }
        }
        for(int i=0;i<slabs.Count;i++)
        {
            var slab=slabs[i];
            float deadline=i<match.CollapseAt.Count?match.CollapseAt[i]:0;
            float age=deadline>0?Time.Now-deadline:-2;
            slab.Enabled=lava && age<.38f;
            if(!slab.Enabled) continue;
            slab.Tint=deadline>0 ? new Color(2+.7f*MathF.Sin(Time.Now*30),.04f,.04f) : Color.White;
            float height=age<0?0:-1220*age*age;
            if(CustomHexModel!=null) height-=CustomHexModel.Bounds.Maxs.z*slab.WorldScale.z;
            slab.WorldPosition=ArenaCenter+LavaFloor.Center(i)+Vector3.Up*height;
        }
        foreach(int id in rain.Keys.ToArray())
        {
            if(coins && match.Drops.Any(d=>d.Id==id)) continue;
            if(coins && rain[id].Warning!=null) Blast(rain[id].Warning.WorldPosition);
            rain[id].Mesh.GameObject.Destroy();
            rain[id].Warning?.GameObject.Destroy();
            rain.Remove(id);
        }
        if(!coins) return;
        foreach(var d in match.Drops)
        {
            if(!rain.TryGetValue(d.Id,out var props))
            {
                var model=d.Value switch {
                    1=>Asset(CoveMesh.Layer.Bronze),3=>Asset(CoveMesh.Layer.Silver),
                    5=>Asset(CoveMesh.Layer.GoldCoin),_=>mineModel
                };
                props=(Prop("Drop",model), d.Value==0 ? Prop("Blast zone",Asset(CoveMesh.Layer.Warning)) : null);
                rain.Add(d.Id,props);
            }
            var pos=ArenaCenter+d.Position;
            props.Mesh.WorldPosition=pos+Vector3.Up*CoinRain.Height(d);
            if(d.Value>0) props.Mesh.WorldRotation=Rotation.From(-20,0,0)*Rotation.FromYaw(Time.Now*140);
            else
            {
                props.Mesh.WorldScale=Vector3.One*1.65f;
                props.Warning.WorldPosition=pos;
                props.Warning.Tint=new Color(1.7f+.6f*MathF.Sin(Time.Now*22),1,1);
            }
        }
    }
}

public sealed partial class BoardGameManager
{
    [Rpc.Broadcast(NetFlags.HostOnly)]
    internal void LavaSplash(Vector3 offset)
    {
        if(!Application.IsDedicatedServer) GetComponent<BoardView>()?.SplashAt(offset);
    }
}
