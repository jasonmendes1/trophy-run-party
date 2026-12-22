using System;
using static System.MathF;

// The Blender bake supplies both the road cross sections and the scenery.
// x measures progress on the main circuit. Both routes meet at the same x.
internal sealed class KartCircuit
{
    internal const float Step=32, Divider=40;
    public float[][] Rows {get;set;}
    public int[][] Cuts {get;set;}
    public int[][] Jumps {get;set;}
    public int[][] Pads {get;set;}
    public int[] Boxes {get;set;}
    static KartCircuit cached;
    internal static KartCircuit Map=>cached??=FileSystem.Mounted.ReadJson<KartCircuit>("ui/karts/circuit/route.json");
    static float Sample(float x)
    {
        float d=x%RivalGame.Lap;
        return (d<0?d+RivalGame.Lap:d)/Step;
    }

    internal bool Split(float x)
    {
        float u=Sample(x);
        foreach(var cut in Cuts)if(u>=cut[0] && u<cut[1])return true;
        return false;
    }

    internal bool Air(float x)
    {
        float u=Sample(x);
        foreach(var j in Jumps)if(u>=j[0] && u<j[0]+j[1])return true;
        return false;
    }

    static Vector3 Point(float[] row,int k,float y)
    {
        float w=y/320;
        return new Vector3(row[k]+row[k+3]*w,row[k+1]+row[k+4]*w,row[k+2]+row[k+5]*w);
    }

    internal Vector3 Position(float x,float y)
    {
        float u=Sample(x);
        int i=(int)u%Rows.Length;
        bool bridge=y>Divider && Split(x);
        int k=bridge?6:0;
        float offset=bridge?y-184:y;
        var pos=Vector3.Lerp(Point(Rows[i],k,offset),Point(Rows[(i+1)%Rows.Length],k,offset),u-(int)u);
        foreach(var j in Jumps)
        {
            float t=(u-j[0])/j[1];
            if(t<0 || t>=1)continue;
            float start=Rows[j[0]][2],end=Rows[j[0]+j[1]][2];
            // Ballistic arc from the orange lip to the receiving deck.
            return pos.WithZ(start+(end-start)*t+4*t*(1-t)*j[1]*5.4f);
        }
        return pos;
    }

    internal Vector3 Forward(float x,float y)=>(Position(x+32,y)-Position(x-32,y)).WithZ(0).Normal;

    internal bool Boost(float x,float next,float lane)
    {
        float u=Sample(x);
        foreach(var pad in Pads)
            if(u<pad[0] && u+(next-x)/Step>=pad[0] && Abs(lane-pad[1])<87)return true;
        return false;
    }

    internal float Target(float x,float y,int seat)
    {
        float u=Sample(x);
        foreach(var c in Cuts)
        {
            if(u>=c[0] && u<c[1])return y>Divider?184:-135;
            if(u>=c[0]-19 && u<c[0])return (seat+c[0]/100)%2==1?184:-135;
        }
        foreach(var pad in Pads)if(u<=pad[0] && pad[0]-u<20)return pad[1];
        return 0;
    }

    internal string Sign(float x)
    {
        float u=Sample(x);
        foreach(var c in Cuts)if(u>=c[0]-21 && u<c[0])return "Left · shortcut    /    Right · main road";
        foreach(var j in Jumps)if(u>=j[0]-16 && u<j[0])return "Launch ramp · Hold W";
        return null;
    }
}

internal sealed class MeshBake
{
    public float[] Points {get;set;}
    public int[] Faces {get;set;}
}

internal sealed partial class CoveMesh
{
    Model Archipelago(Material material)
    {
        var bake=FileSystem.Mounted.ReadJson<MeshBake>("ui/karts/circuit/islands.json");
        return BuildBake(material,bake,new BBox(new(-15001,-15001,-200),new Vector3(15001,15001,3000)));
    }

    public Model BuildBake(Material material,MeshBake bake,BBox bounds)
    {
        var f=bake.Faces;
        var p=bake.Points;
        scale=1;
        Vector3 LocalPoint(int i)=>new(-p[3*i+1],p[3*i],p[3*i+2]);
        var model=Model.Builder;
        for(int start=0;start<f.Length;start+=64000)
        {
            vertices.Clear();
            for(int i=start;i<Min(start+64000,f.Length);i+=4)
                Tri(LocalPoint(f[i]),LocalPoint(f[i+1]),LocalPoint(f[i+2]),f[i+3]);
            var mesh=new Mesh(material);
            mesh.CreateVertexBuffer(vertices.Count,vertices);
            mesh.Bounds=bounds;
            model.AddMesh(mesh);
        }
        return model.Create();
    }
}
