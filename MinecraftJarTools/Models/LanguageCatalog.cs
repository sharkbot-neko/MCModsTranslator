using System.Text.RegularExpressions;

namespace MinecraftJarTools.Models;

public static class LanguageCatalog
{
    public static IReadOnlyList<LanguageOption> All { get; } = new List<LanguageOption>
    {
        new("ja_jp", "日本語"),
        new("en_us", "English (United States)"),
        new("en_gb", "English (United Kingdom)"),
        new("zh_cn", "中文 (简体)"),
        new("zh_tw", "中文 (繁體)"),
        new("ko_kr", "한국어"),
        new("de_de", "Deutsch"),
        new("fr_fr", "Français"),
        new("es_es", "Español (España)"),
        new("es_mx", "Español (México)"),
        new("it_it", "Italiano"),
        new("pt_br", "Português (Brasil)"),
        new("pt_pt", "Português (Portugal)"),
        new("ru_ru", "Русский"),
        new("pl_pl", "Polski"),
        new("tr_tr", "Türkçe"),
        new("nl_nl", "Nederlands"),
        new("sv_se", "Svenska"),
        new("fi_fi", "Suomi"),
        new("da_dk", "Dansk"),
        new("nb_no", "Norsk bokmål"),
        new("cs_cz", "Čeština"),
        new("hu_hu", "Magyar"),
        new("el_gr", "Ελληνικά"),
        new("id_id", "Bahasa Indonesia"),
        new("th_th", "ไทย"),
        new("vi_vn", "Tiếng Việt"),
        new("uk_ua", "Українська"),
        new("ro_ro", "Română"),
        new("bg_bg", "Български"),
        new("sk_sk", "Slovenčina"),
        new("hr_hr", "Hrvatski"),
        new("sl_si", "Slovenščina"),
        new("et_ee", "Eesti"),
        new("lv_lv", "Latviešu"),
        new("lt_lt", "Lietuvių"),
        new("ar_sa", "العربية"),
        new("he_il", "עברית"),
        new("hi_in", "हिन्दी"),
        new("fa_ir", "فارسی"),
        new("ca_es", "Català"),
        new("eu_es", "Euskara"),
        new("gl_es", "Galego")
    };

    public static LanguageOption? Find(string code)
    {
        return All.FirstOrDefault(option => string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase));
    }
}

public static class LanguageCodes
{
    private static readonly Regex CodePattern = new(
        @"^[A-Za-z]{2,3}(?:[_-][A-Za-z]{2,4})?$",
        RegexOptions.Compiled);

    private static readonly Dictionary<string, string> DeepLTargets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ar_sa"] = "AR",
        ["bg_bg"] = "BG",
        ["cs_cz"] = "CS",
        ["da_dk"] = "DA",
        ["de_de"] = "DE",
        ["el_gr"] = "EL",
        ["en_gb"] = "EN-GB",
        ["en_us"] = "EN-US",
        ["es_es"] = "ES",
        ["es_mx"] = "ES",
        ["et_ee"] = "ET",
        ["fi_fi"] = "FI",
        ["fr_fr"] = "FR",
        ["hu_hu"] = "HU",
        ["id_id"] = "ID",
        ["it_it"] = "IT",
        ["ja_jp"] = "JA",
        ["ko_kr"] = "KO",
        ["lt_lt"] = "LT",
        ["lv_lv"] = "LV",
        ["nb_no"] = "NB",
        ["nl_nl"] = "NL",
        ["pl_pl"] = "PL",
        ["pt_br"] = "PT-BR",
        ["pt_pt"] = "PT-PT",
        ["ro_ro"] = "RO",
        ["ru_ru"] = "RU",
        ["sk_sk"] = "SK",
        ["sl_si"] = "SL",
        ["sv_se"] = "SV",
        ["tr_tr"] = "TR",
        ["uk_ua"] = "UK",
        ["zh_cn"] = "ZH-HANS",
        ["zh_tw"] = "ZH-HANT"
    };

    /// <summary>
    /// ユーザー入力やファイル名から Minecraft の言語コードを作成します。
    /// "ja" のような短縮形は "ja_jp" に補完します。
    /// </summary>
    public static string NormalizeMinecraft(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var token = raw.Trim().Split(' ', '\t', '/', '\\', '.')[0].Trim();
        if (!CodePattern.IsMatch(token))
        {
            return token.ToLowerInvariant();
        }

        var normalized = token.Replace('-', '_').ToLowerInvariant();
        if (normalized.Contains('_'))
        {
            return normalized;
        }

        var match = LanguageCatalog.All.FirstOrDefault(option =>
            option.Code.StartsWith(normalized + "_", StringComparison.OrdinalIgnoreCase));
        return match?.Code ?? normalized;
    }

    public static string ToBcp47(string minecraftCode)
    {
        var parts = minecraftCode.Split('_', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0].ToLowerInvariant()}-{parts[1].ToUpperInvariant()}"
            : parts.FirstOrDefault()?.ToLowerInvariant() ?? string.Empty;
    }

    public static string ToGoogle(string minecraftCode) => ToBcp47(minecraftCode);

    public static string ToGoogleCloud(string minecraftCode)
    {
        return minecraftCode.ToLowerInvariant() switch
        {
            "zh_cn" => "zh-CN",
            "zh_tw" => "zh-TW",
            _ => minecraftCode.Split('_')[0].ToLowerInvariant()
        };
    }

    public static string ToMyMemory(string minecraftCode) => ToBcp47(minecraftCode);

    public static string ToLibreTranslate(string minecraftCode)
    {
        var parts = minecraftCode.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var baseCode = parts.FirstOrDefault()?.ToLowerInvariant() ?? string.Empty;
        return minecraftCode.Equals("zh_tw", StringComparison.OrdinalIgnoreCase) ? "zt" : baseCode;
    }

    public static string ToAzure(string minecraftCode)
    {
        return minecraftCode.ToLowerInvariant() switch
        {
            "zh_cn" => "zh-Hans",
            "zh_tw" => "zh-Hant",
            "pt_br" => "pt",
            "pt_pt" => "pt-pt",
            "en_gb" => "en",
            "en_us" => "en",
            "es_mx" => "es",
            "es_es" => "es",
            "fr_fr" => "fr",
            _ => minecraftCode.Split('_')[0].ToLowerInvariant()
        };
    }

    public static string ToDeepLTarget(string minecraftCode)
    {
        return DeepLTargets.TryGetValue(minecraftCode, out var code)
            ? code
            : minecraftCode.Split('_')[0].ToUpperInvariant();
    }

    public static string ToDeepLSource(string minecraftCode)
    {
        return minecraftCode.ToLowerInvariant() switch
        {
            "en_gb" or "en_us" => "EN",
            "pt_br" or "pt_pt" => "PT",
            "zh_cn" or "zh_tw" => "ZH",
            "nb_no" => "NB",
            _ => minecraftCode.Split('_')[0].ToUpperInvariant()
        };
    }
}
