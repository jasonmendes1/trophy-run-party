// Blender bakes both the screen pass and the 3D exhaust at 30 fps (Art/build_turbo.py).
internal sealed class TurboClip
{
    public const int Count=18;
    public static int Frame=>(int)(Time.Now*30)%Count;
    public float[][] Frames {get;set;}
    public int[] Triangles {get;set;}

    public static Model[] Load()
    {
        var clip=FileSystem.Mounted.ReadJson<TurboClip>("ui/karts/turbo/jet.json");
        var material=Material.Load("materials/default/vertex_color.vmat");
        var frames=new Model[Count];
        for(int i=0;i<Count;i++)
            frames[i]=new CoveMesh().JetFrame(material,clip.Frames[i],clip.Triangles);
        return frames;
    }
}

internal sealed partial class CoveMesh
{
    internal Model JetFrame(Material material,float[] xyz,int[] faces)
    {
        scale=1;
        // Blender jet points down local X, the exhaust points aft in Source.
        Vector3 Point(int i)=>new(-xyz[i*3+1],-xyz[i*3],xyz[i*3+2]);
        for(int i=0;i<faces.Length;i+=4)
            Tri(Point(faces[i]),Point(faces[i+2]),Point(faces[i+1]),faces[i+3]);
        var mesh=new Mesh(material);
        mesh.CreateVertexBuffer(vertices.Count,vertices);
        mesh.Bounds=new BBox(new(-115,-36,-36),new Vector3(2,36,36));
        return Model.Builder.AddMesh(mesh).Create();
    }
}
