using System;
using Sandbox.Audio;

// Keep each player's preferences separate from the host and the engine's master mix.
internal static class CoveAudio
{
    internal static readonly Channel Effects = new("Game", "effects");
    internal static readonly Channel Music = new("Music", "music");

    internal sealed class Channel(string parent, string key)
    {
        readonly string name = $"cove.{key}";
        Mixer bus;
        Mixer master;

        internal int Percent
        {
            get => Math.Clamp(Game.Cookies.Get(name, 100), 0, 100);
            set
            {
                int level = Math.Clamp(value, 0, 100);
                if (level == Percent) return;
                Game.Cookies.Set(name, level);
                Target.Volume = level / 100f;
            }
        }

        // A scene or audio restart can replace the mixer tree.
        internal Mixer Target
        {
            get
            {
                if (bus != null && master == Mixer.Master) return bus;
                master = Mixer.Master;
                bus = Mixer.FindMixerByName(name);
                if (bus == null)
                {
                    bus = (Mixer.FindMixerByName(parent) ?? master).AddChild();
                    bus.Name = name;
                }
                bus.Volume = Percent / 100f;
                return bus;
            }
        }
    }
}
