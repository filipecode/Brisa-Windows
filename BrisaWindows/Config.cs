using System.IO;
using System.Text.Json;

namespace Brisa;

public sealed class AppConfig
{
    public bool TemaClaro { get; set; } = false;
    public bool SemRecomendacoes { get; set; } = false;
    public string? ModoRecomendacoes { get; set; } // "todas", "inscritos", "desligadas"
    public string Idioma { get; set; } = "auto"; // "auto", "pt", "en", "es"
    public double Zoom { get; set; } = 1.0;
    public string PreCarregar { get; set; } = "desligado"; // "desligado", "principais", "todas"
    public List<string> AbasOcultas { get; set; } = new();
    public double WindowWidth { get; set; } = 1440;
    public double WindowHeight { get; set; } = 900;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public bool WindowMaximized { get; set; } = false;

    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brisa");

    public static string ConfigPath => Path.Combine(DataDir, "config.json");
    public static string AvatarPath => Path.Combine(DataDir, "avatar.bin");
    public static string WebViewDataDir => Path.Combine(DataDir, "WebView2Data");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static AppConfig Load()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json);
                if (cfg != null)
                {
                    cfg.AbasOcultas ??= new List<string>();
                    cfg.Zoom = Math.Clamp(cfg.Zoom, 0.5, 2.0);
                    if (cfg.ModoRecomendacoes is not ("todas" or "inscritos" or "desligadas"))
                        cfg.ModoRecomendacoes = cfg.SemRecomendacoes ? "desligadas" : "inscritos";
                    return cfg;
                }
            }
        }
        catch
        {
            // Se o arquivo estiver corrompido, volta para o padrão limpo.
        }
        return new AppConfig { ModoRecomendacoes = "inscritos" };
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var json = JsonSerializer.Serialize(this, JsonOpts);
            File.WriteAllText(ConfigPath, json);
        }
        catch
        {
            // Ignora falha pontual de disco
        }
    }
}
