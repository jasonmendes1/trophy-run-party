using System;

public sealed class BoardBuilder : Component
{
    [Property] public Model Deck { get; set; } = Model.Load( "models/dev/box.vmdl" );
    [Property] public Model Pad { get; set; } = Model.Load( "models/dev/sphere.vmdl" );
    [Property] public Material Wood { get; set; } = Material.Load( "materials/sbox/floor/wooden_flooring_a.vmat" );
    [Property] public Model Captain { get; set; } = Model.Load("models/crew/captain.vmdl");
    [Property] public Model Pinch { get; set; } = Model.Load("models/crew/pinch.vmdl");
    [Property] public Model Skipper { get; set; } = Model.Load("models/crew/skipper.vmdl");
    [Property] public Model Inky { get; set; } = Model.Load("models/crew/inky.vmdl");

    public Model CharacterModel(int index) => index switch {
        1 => Pinch, 2 => Skipper, 3 => Inky, _ => Captain
    };

    public const int Graveyard = 58;
    public const float MapScale = 1.58f;
    // East, north, elevation. Two inner routes rejoin before the next chest.
    internal static Vector3[] Points => new Vector3[] {
        new(-215,-470,0),new(-102,-507,0),new(14,-532,0),new(130,-505,0),new(244,-445,10),
        new(361,-491,14),new(473,-536,18),new(592,-524,20),new(714,-470,32),
        new(812,-395,55),new(873,-282,91),new(852,-165,94),new(770,-71,94),
        new(675,12,95),new(603,113,95),new(617,228,98),new(639,346,103),
        new(525,410,104),new(403,456,110),new(276,438,110),new(155,377,120),
        new(24,316,132),new(-95,359,127),new(-207,438,125),
        new(-332,491,121),new(-460,475,120),new(-562,391,117),new(-651,300,98),
        new(-767,250,81),new(-864,167,63),new(-889,38,61),new(-824,-79,58),
        new(-703,-135,45),new(-600,-201,32),new(-556,-310,21),new(-490,-417,18),
        new(-405,-491,13),new(-305,-407,9),
        // Reef Run
        new(248,-340,32),new(314,-265,58),new(418,-244,76),new(500,-169,80),
        new(492,-59,80),new(421,19,71),new(347,96,72),new(301,190,84),
        new(380,257,93),new(422,349,103),
        // Lagoon Run
        new(-261,343,119),new(-360,304,116),new(-449,251,103),new(-495,161,88),
        new(-473,58,77),new(-422,-37,67),new(-454,-136,53),new(-411,-223,40),
        new(-310,-218,24),new(-261,-306,14),
        new(-956,-274,12)
    }.Select(p => p * new Vector3(MapScale,MapScale,1)).ToArray();

    internal static IEnumerable<(int from,int to)> Edges()
    {
        for(int i=0;i<38;i++) yield return (i,(i+1)%38);
        yield return (4,38); yield return (23,48);
        for(int i=38;i<58;i++) yield return (i,i==47 ? 18 : i==57 ? 37 : i+1);
        yield return (Graveyard,32);
    }

    [Button("Rebuild Board")]
    public void Rebuild()
    {
        if ( !Scene.IsEditor ) return;
        foreach ( var old in GameObject.Children.Where( c => c.Name == "Generated board" ).ToArray() )
            old.DestroyImmediate();

        var root = Child( GameObject, "Generated board", Vector3.Zero );
        root.AddComponent<CoveScenery>();
        var tiles = new List<BoardTile>();
        var points = Points;
        for ( int i = 0; i < points.Length; i++ )
        {
            var p = points[i];
            var pos = new Vector3(p.y,-p.x,p.z);
            var go = Child( root, $"Space {i:00}", pos );
            var tile = go.AddComponent<BoardTile>();
            tile.TileId = i;
            tile.Type = BoardSpaces.At(i);
            Shape( go, Pad, new(0,0,-13), new(113,113,26), Color.Parse("#17233e").Value );
            Shape( go, Pad, new(0,0,-7), new(108,108,18), Color.White );
            tile.Surface = Shape( go, Pad, new(0,0,-4), new(99,99,16), Color.White ).GetComponent<ModelRenderer>();
            var sign = Child( go, "Mark", Vector3.Up * 5 );
            sign.LocalRotation = Rotation.From( 90, 0, 0 );
            sign.AddComponent<TextRenderer>();
            BoardSpaces.Paint(tile,3,18);
            tiles.Add( tile );
        }
        foreach ( var (from,to) in Edges() ) tiles[from].NextTiles.Add(tiles[to]);
    }

    static GameObject Child( GameObject parent, string name, Vector3 pos ) =>
        new GameObject( true, name ) { Parent = parent, LocalPosition = pos };

    static GameObject Shape( GameObject parent, Model model, Vector3 pos, Vector3 size, Color tint, Material material = null )
    {
        var go = Child( parent, material == null ? "Disc" : "Timber", pos );
        go.LocalScale = size / model.Bounds.Size;
        var mesh = go.AddComponent<ModelRenderer>();
        mesh.Model = model;
        mesh.MaterialOverride = material;
        mesh.Tint = tint;
        return go;
    }
}
