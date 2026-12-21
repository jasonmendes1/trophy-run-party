public sealed partial class BoardGameManager
{
    private readonly Dictionary<string,int> lastTake = new();
    private RealTimeSince sinceCoin = 1;
    private RealTimeSince sinceHop = 1;
    private RealTimeSince sinceVolley = 1;
    private RealTimeSince sinceHull = 1;
    private RealTimeSince sinceDash = 1;

    // One host broadcast includes the host. Never replay from replicated state changes.
    [Rpc.Broadcast(NetFlags.HostOnly | NetFlags.Reliable)]
    internal void PlayCue(string cue, float delay = 0)
    {
        if (Application.IsDedicatedServer) return;
        if (cue == "coin") { if (sinceCoin < .18f) return; sinceCoin = 0; }
        if (cue == "hop") { if (sinceHop < .14f) return; sinceHop = 0; }
        if (cue == "volley") { if (sinceVolley < .16f) return; sinceVolley = 0; }
        if (cue == "hull") { if (sinceHull < .12f) return; sinceHull = 0; }
        if (cue == "dash") { if (sinceDash < .16f) return; sinceDash = 0; }
        if (cue is "coin" or "hop" or "land" or "dice" or "settle" or "double" or "ink" or "punch" or "walk" or "sand")
        {
            int take = lastTake.TryGetValue(cue, out var previous)
                ? (previous + System.Random.Shared.Next(1, 4)) % 4
                : System.Random.Shared.Next(4);
            lastTake[cue] = take;
            cue += take;
        }
        var file = SoundFile.Load($"sounds/cove/{cue}.wav");
        if (file == null) return;

        var sound = Sound.PlayFile(file, delay: delay);
        if (!sound.IsValid()) return;
        sound.TargetMixer = CoveAudio.Effects.Target;
        sound.ListenLocal = true;
        sound.SpacialBlend = 0;
        sound.DistanceAttenuation = false;
        sound.OcclusionEnabled = false;
    }
}
