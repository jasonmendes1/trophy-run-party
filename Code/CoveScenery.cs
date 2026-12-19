using static System.MathF;

public sealed class CoveScenery : Component, Component.ExecuteInEditor
{
    [Property] public Material LandscapeMaterial {get;set;} = Material.Load("materials/default/vertex_color.vmat");
    SceneObject landscape, ship, surf;

    protected override void OnEnabled() => RefreshLandscape();
    protected override void OnDisabled() => Clear();

    void Clear()
    {
        landscape?.Delete();
        ship?.Delete();
        surf?.Delete();
    }

    [Button("Refresh Landscape")]
    public void RefreshLandscape()
    {
        Clear();
        SceneObject Create(CoveMesh.Layer layer) =>
            new SceneObject(Scene.SceneWorld,new CoveMesh().Build(LandscapeMaterial,layer),WorldTransform);
        landscape=Create(CoveMesh.Layer.Islands);
        ship=Create(CoveMesh.Layer.Ship);
        surf=Create(CoveMesh.Layer.Surf);
    }

    protected override void OnUpdate()
    {
        if(Scene.IsEditor || !ship.IsValid()) return;
        float t=Time.Now;
        ship.Transform=WorldTransform.ToWorld(new Transform(Vector3.Up*Sin(t*1.65f)*6,
            Rotation.From(Sin(t)*2,Sin(t*.7f)*3,Cos(t*1.65f)*1.5f)));
        surf.Transform=WorldTransform.ToWorld(new Transform(new Vector3(3*Sin(t*2),4*Cos(t),4*Sin(t*3))));
    }
}
