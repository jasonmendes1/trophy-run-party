using System;

// Each local scene owns its soundtrack. Only the match state needs to replicate.
internal sealed class MusicManager
{
    const string Lobby = "menu_lobby";
    const string Victory = "victory_jingle";
    const float Crossfade = .65f;
    SoundHandle playing;
    string current;

    static string Track(BoardGameManager match)
    {
        if (match == null || match.Phase == TurnPhase.WaitingForPlayers) return Lobby;
        if (match.Phase == TurnPhase.Finished ||
            (match.Phase == TurnPhase.ResultsScreen && match.Players.Any(p => p.Placement == 1 && p.Prize > 0)))
            return Victory;
        if (match.Phase == TurnPhase.Battle) return "minigame_chaos";
        if (match.Phase == TurnPhase.ActiveMatch && match.Challenge?.GameMode is RiffTide) return "riff_tide";
        if (match.InArena)
            return match.Challenge?.GameMode is RivalGame { Race: true }
                ? "minigame_race" : "minigame_chaos";

        return match.Round > 0 && match.TotalRounds - match.Round < 2
            ? "board_final_turns" : "board_normal";
    }

    public void Update(BoardGameManager match = null)
    {
        if (Application.IsDedicatedServer) return;
        var next = Track(match);
        if (current != next)
        {
            // The five background WAVs loop in the audio engine via their import metadata.
            var file = SoundFile.Load($"sounds/music/{next}.wav");
            if (playing.IsValid()) playing.Stop(next == Victory ? .22f : Crossfade);
            current = next;
            playing = file == null ? null : Sound.PlayFile(file);
            if (!playing.IsValid())
            {
                Log.Warning($"Unable to play music track {next}");
                return;
            }
            playing.TargetMixer = CoveAudio.Music.Target;
            playing.ListenLocal = true;
            playing.SpacialBlend = 0;
            playing.DistanceAttenuation = false;
            playing.OcclusionEnabled = false;
            playing.ReverbEnabled = false;
            playing.Volume = next == Victory ? .48f : next=="riff_tide" ? .65f : 0f;
        }

        // Never restart the fanfare while the podium stays on screen.
        if (current == Victory || !playing.IsValid()) return;
        if(current=="riff_tide")
        {
            playing.Paused=match.MenuOpen && !Networking.IsActive;
            if(!playing.Paused && Math.Abs(playing.Time-match.Elapsed)>.09f)
                playing.Time=match.Elapsed;
            return;
        }
        float target = match?.Phase switch
        {
            TurnPhase.IntroCountdown or TurnPhase.Roulette or TurnPhase.Bonus => .19f,
            TurnPhase.MatchEnded or TurnPhase.ResultsScreen => .14f,
            TurnPhase.ActiveMatch when current == "minigame_race" => .57f,
            TurnPhase.ActiveMatch or TurnPhase.Battle => .34f,
            _ => current == Lobby ? .4f : .31f
        };
        if (match?.MenuOpen == true) target = .12f;
        float step = RealTime.Delta * .4f / Crossfade;
        playing.Volume += Math.Clamp(target - playing.Volume, -step, step);
    }

    public void Stop()
    {
        if (playing.IsValid()) playing.Stop(.25f);
        playing = null;
        current = null;
    }
}
