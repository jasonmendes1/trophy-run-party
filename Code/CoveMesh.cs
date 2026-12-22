using System;
using static System.MathF;

// Map coordinates are east, north, elevation. Convert to Source axes at upload.
internal sealed partial class CoveMesh
{
    readonly List<Vertex> vertices = new();
    readonly Random random = new(714);
    static readonly Vector3 Z = Vector3.Up;
    static readonly Vector3 X = new(1,0,0), Y = new(0,1,0);
    float scale = BoardBuilder.MapScale;
    Vector3 Axis(Vector3 p) => new(p.y*scale,-p.x*scale,p.z);
    static Vector3 Rad(float a) => new(Cos(a),Sin(a),0);
    float R(float a,float b) => a+(b-a)*random.NextSingle();
    static Color C(int rgb) => Color.FromBytes((rgb>>16)&255,(rgb>>8)&255,rgb&255);

    void Tri(Vector3 a,Vector3 b,Vector3 c,int rgb)
    {
        var normal = Vector3.Cross(Axis(b-a),Axis(c-a)).Normal;
        var color = (Color32)C(rgb);
        var tangent = Vector3.Cross(normal,Abs(normal.z)>.95f ? X : Z).Normal;
        var v = new Vertex { Normal=normal, Color=color, Tangent=new Vector4(tangent,1) };
        v.Position=Axis(a); vertices.Add(v);
        v.Position=Axis(b); vertices.Add(v);
        v.Position=Axis(c); vertices.Add(v);
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
    {
        Tri(a,b,c,color);
        Tri(c,d,a,color);
    }

    void Beam(Vector3 a,Vector3 b,float width,float height,int color)
    {
        var dir=(b-a).Normal;
        var w=Vector3.Cross(Abs(dir.z)>.99f ? X : Z,dir).Normal*width/2;
        var h=Vector3.Cross(dir,w).Normal*height/2;
        Quad(a-w+h,b-w+h,b+w+h,a+w+h,color);
        Quad(a+w-h,b+w-h,b-w-h,a-w-h,color);
        Quad(a-w-h,b-w-h,b-w+h,a-w+h,color);
        Quad(b+w-h,a+w-h,a+w+h,b+w+h,color);
        Quad(a+w-h,a-w-h,a-w+h,a+w+h,color);
        Quad(b-w-h,b+w-h,b+w+h,b-w+h,color);
    }

    void Cone(Vector3 p,float bottom,float top,float height,int color,int sides=10,float ratio=1)
    {
        Vector3 Ring(int i) => Rad(i*Tau/sides)*new Vector3(1,ratio,1);
        for(int i=0;i<sides;i++)
        {
            var a=Ring(i);
            var b=Ring(i+1);
            var q=p+Z*height;
            Quad(p+a*bottom,p+b*bottom,q+b*top,q+a*top,color);
            if(top>0) Tri(q,q+a*top,q+b*top,color);
        }
    }

    void Rock(Vector3 p,float r,int color)
    {
        Cone(p,r,r*.79f,r*.7f,color,6,.86f);
        Cone(p+Z*r*.7f,r*.79f,r*.38f,r*.44f,color,6,.86f);
    }

    public enum Layer { Islands, Ship, Surf, Mine, Arena, Lava, Void, Platform, Slab, Bronze, Silver, GoldCoin, Warning, Track, Hurdle, Gate, Rival, Reef, Archipelago, Crown, Glider, Sloop, CupChest, Gym, PierDeck, PierCrate, PierPost, PierBomb, PierSpeed, PierExtra, PierHeat, PierFlood }

    public Model Build(Material material,Layer layer,RivalMode mode=RivalMode.Broadside)
    {
        switch(layer)
        {
            case >= Layer.PierDeck and <= Layer.PierFlood: scale=1; PierModel(layer); break;
            case Layer.Gym: scale=1; SchoolGym(); break;
            case Layer.Track: scale=1; Route(RivalMode.Hurdles); break;
            case Layer.Reef: scale=1; Route(RivalMode.Gates); break;
            case Layer.Archipelago: return Archipelago(material);
            case Layer.Rival: RivalStage(mode); break;
            case Layer.Glider: scale=1; Glider(); break;
            case Layer.CupChest: scale=1; CupChest(); break;
            case Layer.Sloop: scale=1; Sloop(); break;
            case Layer.Crown: scale=1; CrownModel(); break;
            case Layer.Hurdle: scale=1; Hurdle(); break;
            case Layer.Gate: scale=1; SpeedGate(); break;
            case Layer.Lava: scale=1; HazardPit(true); break;
            case Layer.Void: scale=1; HazardPit(false); break;
            case Layer.Platform: scale=1; Platform(); break;
            case Layer.Slab: scale=1; Slab(); break;
            case Layer.Bronze: scale=1; Token(1); break;
            case Layer.Silver: scale=1; Token(3); break;
            case Layer.GoldCoin: scale=1; Token(5); break;
            case Layer.Warning: scale=1; Hoop(CoinRain.BlastRadius,11,4,0xff1212); break;
            case Layer.Arena: scale=1; Arena(); break;

            case Layer.Mine: scale=1; Mine(); break;
            case Layer.Ship: Ship(); break;
            case Layer.Surf: Surf(); break;
            default: Landscape(); scale=1; Routes(); break;
        }
        var mesh=new Mesh(material);
        mesh.CreateVertexBuffer(vertices.Count,vertices);
        if(layer is Layer.Track or Layer.Reef) mesh.Bounds=new BBox(new(-3300,-8000,-200),new Vector3(13500,8000,1000));
        else if (layer is Layer.Mine)
            mesh.Bounds=new BBox(new Vector3(-35,-35,-1),new Vector3(35,35,64));
        else mesh.Bounds=new BBox(new(-8500,-8500,-200),new Vector3(8500,8500,1000));
        return Model.Builder.AddMesh(mesh).Create();
    }
}
