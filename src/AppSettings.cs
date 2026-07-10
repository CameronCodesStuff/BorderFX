using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BorderFX;

public enum BorderMode
{
    Static,
    Rainbow,
    Wave,
    Pulse,
    Breathe,
    Strobe,
    Gradient,
    Heartbeat,
    Fire,
    Aurora,
    NeonFlicker,
    ColorJump,
    Ripple,
    Comet,
    DualComet,
    SpectrumRing,
    Sparkle
}

public class AppSettings
{
    public bool Enabled { get; set; } = true;
    public BorderMode Mode { get; set; } = BorderMode.Rainbow;
    public string PrimaryColor { get; set; } = "#00E5FF";
    public string SecondaryColor { get; set; } = "#FF2D95";
    public int Speed { get; set; } = 55;
    public int Thickness { get; set; } = 4;
    public int Glow { get; set; } = 70;
    public bool ShowOnFullscreen { get; set; } = true;
    public bool ActiveOverride { get; set; } = false;
    public string ActiveColor { get; set; } = "#FFFFFF";
    public List<string> GradientColors { get; set; } = new() { "#00E5FF", "#7C4DFF", "#FF2D95", "#FF6B35" };

    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BorderFX");
    static string FilePath => Path.Combine(Dir, "settings.json");
    static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Opts));
        }
        catch { }
    }
}
