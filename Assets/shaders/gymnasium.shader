import sbox.surface.v1;

public struct GymPaint
{
    public float4 Color : COLOR0;
}

[Features( FeatureSet.Sbox ), VertexLayout( VertexLayout.Standard ), Stream( Stream.Color )]
public struct Gymnasium : ISurface
{
    typealias Varyings = GymPaint;

    public void Vertex( inout WorldVertexInput v, inout Varyings paint )
    {
        paint.Color.rgb = SrgbGammaToLinear( paint.Color.rgb );
        // Carry the varnish mask through the unused alpha channel.
        paint.Color.a = v.ObjectPosition.z < 1.0 && v.ObjectNormal.z > 0.99 ? 1.0 : 0.0;
    }

    public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
    {
        float3 paint = i.Varyings.Color.rgb;
        // SchoolGym reserves pure white for the fluorescent tubes.
        float lamp = step( 0.995, min( paint.r, min( paint.g, paint.b ) ) );
        o.Albedo = paint;
        float varnish = i.Varyings.Color.a;
        o.Roughness = lerp( 0.78, 0.28, varnish );
        o.Opacity = 1.0;
        o.Emission = paint * lerp( 0.48, 0.33, varnish ) + lamp * float3( 7.6, 7.9, 8.0 );
    }
}
