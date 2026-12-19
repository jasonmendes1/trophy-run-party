public sealed partial class BoardGameManager
{
    // One host broadcast includes the host. Never replay from replicated state changes.
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    internal void PlayCue(string cue, float delay = 0)
    {
        if (Application.IsDedicatedServer) return;
        var file = SoundFile.Load($"sounds/cove/{cue}.wav");
        if (file == null) return;

        var sound = Sound.PlayFile(file, delay: delay);
        if (!sound.IsValid()) return;
        sound.ListenLocal = true;
        sound.SpacialBlend = 0;
        sound.DistanceAttenuation = false;
        sound.OcclusionEnabled = false;
    }
}
