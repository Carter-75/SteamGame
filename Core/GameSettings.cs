using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace SteamGame.Core;

public sealed class GameSettings
{
    public bool Fullscreen { get; set; } = false;
    public bool VSync { get; set; } = true;
    public float MasterVolume { get; set; } = 0.8f;
    public float AmbientVolume { get; set; } = 0.7f;
    public float MusicVolume { get; set; } = 0.7f;
    public float SfxVolume { get; set; } = 0.8f;
    public float Brightness { get; set; } = 0.4f;

    public void Apply(GraphicsDeviceManager graphics)
    {
        graphics.SynchronizeWithVerticalRetrace = VSync;
        graphics.IsFullScreen = Fullscreen;
        graphics.ApplyChanges();
        SoundEffect.MasterVolume = MasterVolume;
    }
}
