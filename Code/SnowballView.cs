using System;

public sealed partial class BoardView
{
    readonly List<PointLight> gymLights=new();
    Model litGym;
    readonly List<(Vector3 Center,float Start)> snowPuffs=new();
    float savedSnowFov, savedSnowNear;
    static readonly Color PackedSnow=new(1.48f,1.67f,1.92f);

    internal void SnowPuff(Vector3 point)=>snowPuffs.Add((point,Time.Now));

    void ResetSnowView()
    {
        if(savedSnowFov==0) return;
        ViewCamera.FieldOfView=savedSnowFov;
        ViewCamera.ZNear=savedSnowNear;
        savedSnowFov=0;
        foreach(var light in gymLights) light.Enabled=false;
        snowPuffs.Clear();
    }

    void SnowViewFrame()
    {
        if(savedSnowFov==0)
        {
            savedSnowFov=ViewCamera.FieldOfView;
            savedSnowNear=ViewCamera.ZNear;
            ViewCamera.FieldOfView=86;
            ViewCamera.ZNear=2;
        }
        if(litGym==null || gymLights.Count==0)
        {
            litGym=new CoveMesh().Build(Material.Load("materials/gymnasium.vmat"),CoveMesh.Layer.Gym);
            int index=0;
            foreach(int x in new[]{-360,0,360})
            foreach(int y in new[]{-238,0,238})
            {
                if(index==gymLights.Count) gymLights.Add(Visual("Gym lights").AddComponent<PointLight>());
                var light=gymLights[index++];
                light.Radius=690*RivalGame.GymScale;
                light.Attenuation=.55f;
                light.Shadows=false;
                light.LightColor=new Color(.97f,.99f,1);
                light.Intensity=6f;
                light.WorldPosition=ArenaCenter+new Vector3(x,y,245)*RivalGame.GymScale;
            }
        }
        foreach(var light in gymLights) light.Enabled=true;
        Place(litGym,Vector3.Zero,Color.White,Vector3.One*RivalGame.GymScale);
        GymClock();
        var me=match.LocalPlayer;
        if(me==null || me.Eliminated)
        {
            ViewCamera.WorldPosition=ArenaCenter+new Vector3(0,-375,197)*RivalGame.GymScale;
            ViewCamera.WorldRotation=Rotation.From(25,90,0);
        }
        else
        {
            var look=Rotation.From(match.SnowPitch,match.SnowYaw,0);
            var eye=RivalGame.SnowEye(me);
            ViewCamera.WorldRotation=look;
            ViewCamera.WorldPosition=ArenaCenter+eye;
            var age=me.ActedAt>0 ? Time.Now-me.ActedAt : 10;
            float thrust=MathF.Sin(Math.Clamp(age/.26f,0,1)*MathF.PI);
            float bob=me.Running ? MathF.Sin(Time.Now*13)*.55f : 0;
            float dip=Smooth((age-.16f)/.22f)*(1-Smooth((age-.42f)/.29f));
            var grip=eye+look.Forward*(24+thrust*6)+look.Right*(12-thrust*6)+look.Up*(-10+bob+thrust*6-dip*11);
            grip+=look.Right*2+look.Up*(RivalGame.DuckAmount(me)*1.6f-1);
            var mitten=me.ColorTint;
            void Glove(Vector3 pos,Vector3 size,Color color)
                => Place(board.Pad,pos,color,size*.76f/board.Pad.Bounds.Size).WorldRotation=look;
            Glove(grip-look.Up*4-look.Forward*4,new Vector3(15,9,10),new Color(.06f,.13f,.29f));
            Glove(grip-look.Up*2-look.Forward*2,new Vector3(9,9,9),Color.White);
            Glove(grip,new Vector3(11,10,7),mitten);
            Glove(grip-look.Right*3.4f+look.Up*2,new Vector3(6,4,5),mitten);
            if(age>.42f)
            {
                var center=grip+look.Up*5;
                Disc(center,7,PackedSnow,7);
                for(int i=0;i<9;i++)
                {
                    float a=i*2.4f;
                    Disc(center+look*new Vector3(-1.6f,MathF.Cos(a)*2.5f,MathF.Sin(a)*2.5f),1.4f,PackedSnow,1.5f);
                }
            }
        }
        foreach(var p in match.Combatants)
        {
            if(p==me || p.Eliminated) continue;
            var feet=p.ArenaPosition+Vector3.Up*1.6f;
            Disc(feet,46,p.ShieldUntil>Time.Now?new Color(.12f,2,3):p.ColorTint,2);
            Disc(feet+Vector3.Up,37,new Color(.12f,.16f,.24f),1.2f);
            if(p.DashReady<=Time.Now)
                Disc(RivalGame.SnowEye(p)+p.Facing*16+Rotation.LookAt(p.Facing).Right*14-Vector3.Up*10,12,PackedSnow,12);
            if(p.ShieldUntil>Time.Now)
                for(int i=0;i<12;i++)
                    Disc(feet+Rotation.FromYaw(Time.Now*114+i*30).Forward*32+Vector3.Up*(8+i%4*18),5,new Color(.1f,2,3),7);
        }
        foreach(var s in match.Shots)
        {
            float age=Time.Now-s.Born;
            if(s.Owner==me?.Seat && age<.025f)continue;
            var ball=RivalGame.SnowAt(s,Time.Now);
            Disc(ball,12,PackedSnow,12);
            for(int i=1;i<=5 && age>i*.009f;i++)
            {
                float size=10-i*1.6f;
                Disc(RivalGame.SnowAt(s,Time.Now-i*.009f),size,new Color(.38f,1.28f,2),size);
            }
        }
        for(int i=snowPuffs.Count-1;i>=0;i--)
        {
            var puff=snowPuffs[i];
            float u=(Time.Now-puff.Start)/.42f;
            if(u>=1){ snowPuffs.RemoveAt(i); continue; }
            for(int n=0;n<18;n++)
            {
                var d=Rotation.FromYaw(n*137.5f).Forward*(24+n%5*11);
                float r=(1-u)*(6+n%3*3);
                var pos=puff.Center+d*u+Vector3.Up*(u*(n%7*17)-99*u*u);
                if(pos.z>0) Disc(pos,r,PackedSnow,r);
            }
        }
    }

    static readonly int[] ClockMasks={63,6,91,79,102,109,125,7,127,111};
    void GymClock()
    {
        int seconds=match.Phase==TurnPhase.IntroCountdown ? match.Challenge.GameMode.Duration :
            match.Phase==TurnPhase.ActiveMatch ? Math.Max(0,(int)MathF.Ceiling(match.Challenge.GameMode.Duration-match.Elapsed)) : 0;
        foreach(int s in new[]{-1,1})
        {
            void Bar(float y,float z,float w,float h)
                => Block(new Vector3(532*s,-y*s,242+z)*RivalGame.GymScale,new Vector3(3,w,h)*RivalGame.GymScale,new Color(3,.55f,.08f),Rotation.Identity);
            Bar(-16,9,5,5);
            Bar(-16,-9,5,5);
            for(int i=0;i<3;i++)
            {
                int bits=ClockMasks[i==0?seconds/60:i==1?seconds%60/10:seconds%10];
                float y=i==0?-49:i==1?15:57;
                if((bits&1)!=0) Bar(y,24,24,4);
                if((bits&2)!=0) Bar(y+13,12,4,19);
                if((bits&4)!=0) Bar(y+13,-12,4,19);
                if((bits&8)!=0) Bar(y,-24,24,4);
                if((bits&16)!=0) Bar(y-13,-12,4,19);
                if((bits&32)!=0) Bar(y-13,12,4,19);
                if((bits&64)!=0) Bar(y,0,24,4);
            }
        }
    }
}
