using System;

public sealed partial class BoardView
{
    const float ReachTime=.21f;
    struct GrapplePose
    {
        public bool Reaching, Holding, Struggling, Adjusted;
        public float ReachStart, GripStart, EscapeStart;
    }

    readonly GrapplePose[] grapplePoses=new GrapplePose[8];

    void SelectGrappleClip(PartyPlayerState player,ref string clip,ref float age)
    {
        ref var state=ref grapplePoses[player.Seat];
        bool captive=player.GrabberSeat>=0;
        bool holding=player.HoldingSeat>=0 || player.CarryingProp;
        bool reaching=!captive && (player.Reaching || holding);
        if(reaching && !state.Reaching) state.ReachStart=Time.Now;
        if(holding && !state.Holding) state.GripStart=Time.Now;
        if(state.Struggling && !captive) state.EscapeStart=Time.Now;
        state.Reaching=reaching;
        state.Holding=holding;
        state.Struggling=captive;

        if(captive)
        {
            clip="struggle";
            age=0;
        }
        else if(reaching)
        {
            age=Time.Now-state.ReachStart;
            if(age<ReachTime) clip="reach";
            else
            {
                clip=holding ? "grapple" : "reach_ready";
                age=0;
            }
        }
        else if(state.EscapeStart>0 && Time.Now-state.EscapeStart<.43f)
        {
            clip="break_free";
            age=Time.Now-state.EscapeStart;
        }
    }

    // Both models have been placed for this frame. Use the same positions on
    // spectators and clients without moving either runner in the race simulation.
    void UpdateGrappleContacts()
    {
        bool jetty=match.Phase==TurnPhase.ActiveMatch && match.Challenge.GameMode is RivalGame { Mode:RivalMode.Hurdles };
        foreach(var pair in pawns)
        {
            ref var state=ref grapplePoses[pair.Key];
            var pawn=pair.Value;
            if(state.Adjusted)
            {
                pawn.ClearPhysicsBones();
                state.Adjusted=false;
            }
            if(!jetty || !pawn.Enabled) { state=default; continue; }
            var p=match.Seats[pair.Key];
            if(p.CustomPawnModel!=null || p.HoldingSeat<0 || !pawns.TryGetValue(p.HoldingSeat,out var victim) || !victim.Enabled) continue;
            float grip=Smooth((Time.Now-state.GripStart)/.16f);
            float contact=grip*Smooth((Time.Now-state.ReachStart-.09f)/.14f);
            AlignGrip(pawn,victim,p.Character,match.Seats[p.HoldingSeat].Character,grip,contact);
            state.Adjusted=true;
        }
    }

    static void AlignGrip(SkinnedModelRenderer pawn,SkinnedModelRenderer victim,int character,int target,float grip,float contact)
    {
        var gap=(victim.WorldPosition-pawn.WorldPosition).WithZ(0);
        var forward=gap.Length<.5f ? pawn.WorldRotation.Forward.WithZ(0).Normal : gap.Normal;
        pawn.WorldRotation=Rotation.Slerp(pawn.WorldRotation,Rotation.LookAt(forward),grip);
        if(contact<=0) return;

        // Share the lean between the two models as the spring stretches.
        float spacing=Math.Clamp(gap.Length,46,character==1 ? 64 : 54);
        var lean=forward*((gap.Length-spacing)*.5f*contact);
        pawn.WorldPosition+=lean;
        victim.WorldPosition-=lean;
        float width=target switch { 1=>20, 2=>15, 3=>16, _=>14 };
        var center=victim.WorldPosition+Vector3.Up*(target==1 ? 25 : 28);
        var side=Vector3.Cross(Vector3.Up,forward);
        for(int i=-1;i<=1;i+=2)
        {
            var point=center+side*(i*width)-forward*8;
            var arm=i<0 ? "ArmL" : "ArmR";
            switch(character)
            {
                case 1:
                    // Pinch closes its pincers around the sides of the other runner.
                    FitLimb(pawn,arm,new Vector3(i*53,-8,84),point,contact);
                    break;
                case 3:
                    FitLimb(pawn,i<0 ? "Tentacle5" : "Tentacle6",new Vector3(i*18,-48,-18),point,contact);
                    break;
                default:
                    FitLimb(pawn,arm,new Vector3(i*9,character==2 ? -17 : 0,-61),point,contact);
                    break;
            }
        }
    }

    // Grip points are measured in each Blender rig's local bone coordinates.
    // Preserve the clip's wrist roll and let the shoulders follow its tug cycle.
    static void FitLimb(SkinnedModelRenderer pawn,string key,Vector3 tip,Vector3 point,float weight)
    {
        if(!pawn.TryGetBoneTransformAnimation(key,out var bone)) return;
        var reach=bone.Rotation*(tip*bone.Scale);
        var goal=point-bone.Position;
        if(reach.Length<.01f || goal.Length<.01f) return;
        var turn=Rotation.FromToRotation(reach.Normal,goal.Normal);
        bone.Rotation=Rotation.Slerp(bone.Rotation,turn*bone.Rotation,weight);
        float stretch=Math.Clamp(goal.Length/reach.Length,.84f,1.66f);
        bone.Scale*=1+(stretch-1)*weight;
        bone.Position+=goal.Normal*(Math.Clamp(goal.Length-reach.Length*stretch,-4,8)*weight);
        pawn.TrySetBoneTransform(key,pawn.WorldTransform.ToLocal(bone));
    }
}
