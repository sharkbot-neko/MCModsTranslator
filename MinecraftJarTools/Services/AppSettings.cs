using System.Text.Json;
using System.Text.Json.Serialization;

namespace MinecraftJarTools.Services;

public sealed class AppSettingsData
{
    public string TargetLanguage { get; set; } = "ja_jp";

    public string Provider { get; set; } = "GoogleWeb";

    public bool RetranslateAll { get; set; }

    public Dictionary<string, string> ExtraSettings { get; set; } = new();

    public string LastJarDirectory { get; set; } = string.Empty;
}

public static class AppSettings
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MinecraftJarTools");

    private static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettingsData Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new AppSettingsData();
            }

            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettingsData>(json, Options) ?? new AppSettingsData();
        }
        catch
        {
            return new AppSettingsData();
        }
    }

    public static void Save(AppSettingsData settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var json = JsonSerializer.Serialize(settings, Options);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // 設定の保存失敗はアプリの動作を妨げません。
        }
    }
}
