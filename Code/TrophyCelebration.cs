using System;

public sealed partial class BoardView
{
    static float Smooth(float value)
    {
        float t=Math.Clamp(value,0,1);
        return t*t*(3-2*t);
    }

    void CelebrateTrophy(Vector3 spot,SkinnedModelRenderer pawn)
    {
        float age=Math.Max(0,match.Elapsed);
        float zoom=Smooth(age/1.05f)*Smooth((BoardGameManager.TrophyDuration-age)/.76f);
        var view=Rotation.FromPitch(55-17*zoom);
        ViewCamera.WorldRotation=view;
        ViewCamera.WorldPosition=focus+Vector3.Up*(85*zoom)-view.Forward*(distance-217*zoom);

        float lift=Smooth(age/1.12f);
        float credit=Smooth((age-2.52f)/(BoardGameManager.TrophyCredit-2.52f));
        float dance=Math.Max(0,age-1.38f);
        float hop=MathF.Max(0,MathF.Sin((dance-.14f)*MathF.Tau/1.53f))*zoom;
        pawn.WorldPosition+=Vector3.Up*(hop*22);
        pawn.WorldRotation=Rotation.From(-26+10*zoom,180+360*Smooth(dance/.96f),7*MathF.Sin(dance*7)*zoom);

        // Keep the same Kraken Cup from the altar through the whole lift.
        var start=match.Tiles[match.Destination].WorldPosition+Vector3.Up*108+Rotation.FromPitch(55).Up*76;
        var peak=spot+Vector3.Up*76+view.Up*(87+5*MathF.Sin(age*5))-view.Forward*34;
        var center=Vector3.Lerp(start,peak,lift);
        if(credit>0 && credit<1)
        {
            var hud=GetComponent<BoardHud>()?.Panel;
            var badge=hud?.Descendants.FirstOrDefault(x=>x.HasClass("creditTarget"));
            if(badge!=null && hud.Box.Rect.Width>0 && hud.Box.Rect.Height>0)
            {
                var point=badge.Box.Rect.Center-hud.Box.Rect.Position;
                var ray=ViewCamera.ScreenNormalToRay(new Vector3(point.x/hud.Box.Rect.Width,point.y/hud.Box.Rect.Height,0));
                center=Vector3.Lerp(center,ray.Position+ray.Forward*250,credit)
                    +view.Up*(MathF.Sin(MathF.PI*credit)*23);
            }
        }
        float size=TrophyScale;
        trophy.Enabled=credit<1;
        trophy.WorldScale=Vector3.One*size*(1+.48f*lift)*Math.Max(.001f,1-credit);
        trophy.WorldRotation=view*Rotation.FromPitch(-10)*Rotation.From(0,180+360*lift,9*MathF.Sin(age*4));
        trophy.WorldPosition=center-trophy.WorldRotation*(trophy.Model.Bounds.Center*trophy.WorldScale);

        // Reuse the podium confetti pool for two bursts.
        EnsureConfetti();
        for(int i=0;i<confetti.Count;i++)
        {
            var fleck=confetti[i];
            float t=age-(i%2==0 ? .9f : 1.64f)-i%11*.021f;
            fleck.Enabled=t>=0 && t<1.65f;
            if(!fleck.Enabled) continue;
            float side=i%4<2 ? -1 : 1;
            fleck.WorldPosition=spot+view.Right*(side*(28+t*(56+i*37%146)))
                +Vector3.Up*(53+t*(305+i*47%165)-280*t*t)+view.Forward*(i%47-22);
            fleck.WorldRotation=Rotation.From(i+t*543,i*8+t*410,t*720);
        }
    }
}
