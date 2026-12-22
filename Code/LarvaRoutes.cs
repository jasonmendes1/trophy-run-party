using System;
using static System.MathF;

// The same footprints drive the ruin mesh, runner collision and worm navigation.
// Coordinates are in the arena's XY plane. Nothing can cross a wall by gaining height.
internal sealed class LarvaRoutes
{
    internal const float Cell=120;
    const float Thickness=16;
    internal const float EdgeX=3*Cell, EdgeY=4.5f*Cell, Runner=21, Worm=19;
    internal static readonly RivalGame.Ledge[] Walls=Bulkheads();

    // Nine bays across, six deep. The opposite crew gets the same turns rotated 180 degrees.
    static RivalGame.Ledge[] Bulkheads()
    {
        var walls=new List<RivalGame.Ledge>();
        void Pair(int row,int column,int down,int across)
        {
            float x=(row+down*.5f)*Cell-EdgeX, y=(column+across*.5f)*Cell-EdgeY;
            float depth=down*Cell+Thickness, width=across*Cell+Thickness;
            walls.Add(new(x,y,depth,width,68));
            if(x!=0 || y!=0) walls.Add(new(-x,-y,depth,width,68));
        }
        // Offset entrances from the outside lane, two switchbacks and a central S bend.
        Pair(0,5,1,0);
        Pair(1,1,0,2);
        Pair(1,3,1,0);
        Pair(1,4,0,1);
        Pair(1,4,1,0);
        Pair(1,6,0,2);
        Pair(1,7,2,0);
        Pair(2,1,0,1);
        Pair(2,1,2,0);
        Pair(3,2,0,1);
        Pair(2,5,1,0);
        // Keep the central crossing open for the worm's round start.
        return walls.ToArray();
    }

    // The two outer lanes run uninterrupted from end to end. Spawn in the
    // second bay so players can turn into the maze or throw down the lane.
    internal static Vector3 Spawn(int index,int count,int round)
    {
        int slot=(index+round-1)%count;
        float side=slot is 0 or 3?-1:1;
        float x=slot is 0 or 2?-1.5f:1.5f;
        if(count==3 && slot==0)x=-.5f;
        return new Vector3(x*Cell,side*(EdgeY-Cell*.5f),0);
    }
    internal static readonly LarvaRoutes Map=new();
    readonly Vector3[] corners;
    readonly float[,] cost;
    readonly float[] fromStart;

    LarvaRoutes()
    {
        // Visibility graph over the outer corners of the worm's clearance rectangles.
        var points=new List<Vector3>();
        foreach(var wall in Walls)
            for(int x=-1;x<=1;x+=2)
                for(int y=-1;y<=1;y+=2)
                {
                    var p=new Vector3(wall.X+x*(wall.Depth*.5f+Worm+.1f),wall.Y+y*(wall.Width*.5f+Worm+.1f),0);
                    // Reject corners buried in a joint or beyond the hull.
                    if(Abs(p.x)<=EdgeX-Worm && Abs(p.y)<=EdgeY-Worm && Clear(p,p) && !points.Contains(p))
                        points.Add(p);
                }
        corners=points.ToArray();
        int n=corners.Length;
        cost=new float[n,n];
        fromStart=new float[n];
        for(int i=0;i<n;i++)
            for(int j=0;j<n;j++)
                cost[i,j]=Clear(corners[i],corners[j]) ? (corners[i]-corners[j]).Length : float.PositiveInfinity;
        // The layout is static. Solve the corner-to-corner paths once.
        for(int k=0;k<n;k++)
            for(int i=0;i<n;i++)
                for(int j=0;j<n;j++)
                    cost[i,j]=Min(cost[i,j],cost[i,k]+cost[k,j]);
    }

    static bool Clip(float a,float delta,float half,ref float near,ref float far)
    {
        if(Abs(delta)<.00001f) return Abs(a)<=half;
        float t1=(-half-a)/delta,t2=(half-a)/delta;
        near=Max(near,Min(t1,t2));
        far=Min(far,Max(t1,t2));
        return near<=far;
    }

    static bool Hits(RivalGame.Ledge w,Vector3 a,Vector3 delta,float padding,out float near)
    {
        near=0;
        float far=1;
        return Clip(a.x-w.X,delta.x,w.Depth*.5f+padding,ref near,ref far)
            && Clip(a.y-w.Y,delta.y,w.Width*.5f+padding,ref near,ref far);
    }

    internal static bool Clear(Vector3 a,Vector3 b,float padding=Worm)
    {
        var delta=b-a;
        foreach(var w in Walls)
            if(Hits(w,a,delta,padding,out _)) return false;
        return true;
    }

    // Keep the original direction right up to the first bulkhead or hull face.
    internal static Vector3 Sweep(Vector3 start,Vector3 delta,float padding)
    {
        float fraction=1;
        if(Abs(delta.x)>.00001f)
            fraction=Min(fraction,(EdgeX-padding-Sign(delta.x)*start.x)/Abs(delta.x));
        if(Abs(delta.y)>.00001f)
            fraction=Min(fraction,(EdgeY-padding-Sign(delta.y)*start.y)/Abs(delta.y));
        foreach(var w in Walls)
            if(Hits(w,start,delta,padding,out float near))
                fraction=Min(fraction,near-.1f/Max(.001f,delta.Length));
        return start+delta*Max(0,fraction);
    }

    internal static Vector3 Slide(Vector3 old,Vector3 wanted)
    {
        var x=Sweep(old,Vector3.Forward*(wanted.x-old.x),Runner);
        return Sweep(x,Vector3.Left*(wanted.y-old.y),Runner);
    }

    // Attach the two moving endpoints to the graph each step. No stale route or
    // direct fallback across a wall when a player doubles back around a corner.
    internal float Route(Vector3 start,Vector3 goal,out Vector3 next)
    {
        start=start.WithZ(0);
        goal=goal.WithZ(0);
        if(Clear(start,goal)) { next=goal; return (goal-start).Length; }
        next=start;
        float best=float.PositiveInfinity;
        for(int i=0;i<corners.Length;i++)
        {
            float d=(start-corners[i]).Length;
            fromStart[i]=d>.001f && Clear(start,corners[i]) ? d : float.PositiveInfinity;
        }
        for(int j=0;j<corners.Length;j++)
        {
            if(!Clear(corners[j],goal)) continue;
            float tail=(goal-corners[j]).Length;
            for(int i=0;i<corners.Length;i++)
            {
                float length=fromStart[i]+cost[i,j]+tail;
                if(length>=best) continue;
                best=length;
                next=corners[i];
            }
        }
        return best;
    }
}
