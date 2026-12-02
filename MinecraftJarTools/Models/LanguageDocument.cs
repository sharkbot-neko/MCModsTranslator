using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftJarTools.Models;

/// <summary>
/// 読み込んだ言語ファイルの内容です。JSON (1.13+) と旧形式の .lang の両方を扱います。
/// </summary>
public sealed class LanguageDocument
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly JsonObject? _jsonRoot;
    private readonly List<LangLine>? _langLines;

    private LanguageDocument(string format, string extension, List<LanguageEntry> entries, JsonObject? jsonRoot, List<LangLine>? langLines)
    {
        Format = format;
        Extension = extension;
        Entries = entries;
        _jsonRoot = jsonRoot;
        _langLines = langLines;
    }

    /// <summary>"json" または "lang"。</summary>
    public string Format { get; }

    /// <summary>拡張子 (json / lang)。</summary>
    public string Extension { get; }

    /// <summary>翻訳対象のキーと値。ファイル内の順序を保持します。</summary>
    public IReadOnlyList<LanguageEntry> Entries { get; }

    public static LanguageDocument Parse(string text, string extension)
    {
        var normalized = extension.TrimStart('.').ToLowerInvariant();
        return normalized == "lang" ? ParseLang(text) : ParseJson(text);
    }

    private static LanguageDocument ParseJson(string text)
    {
        var documentOptions = new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip
        };

        JsonObject root;
        try
        {
            using var document = JsonDocument.Parse(text, documentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("言語ファイルの JSON ルートがオブジェクトではありません。");
            }

            // JsonObject を直接使うと重複キーの列挙で例外になるため、
            // JsonDocument から後勝ち（JSON の一般的な解釈）で構築します。
            root = ConvertObject(document.RootElement);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"JSON の解析に失敗しました: {ex.Message}", ex);
        }

        var entries = new List<LanguageEntry>();
        foreach (var pair in root)
        {
            if (pair.Value is JsonValue value && value.TryGetValue<string>(out var stringValue))
            {
                entries.Add(new LanguageEntry(pair.Key, stringValue));
            }
        }

        return new LanguageDocument("json", "json", entries, root, null);
    }

    private static JsonObject ConvertObject(JsonElement element)
    {
        var result = new JsonObject();
        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = ConvertElement(property.Value);
        }

        return result;
    }

    private static JsonArray ConvertArray(JsonElement element)
    {
        var result = new JsonArray();
        foreach (var item in element.EnumerateArray())
        {
            result.Add(ConvertElement(item));
        }

        return result;
    }

    private static JsonNode? ConvertElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => ConvertObject(element),
            JsonValueKind.Array => ConvertArray(element),
            _ => JsonNode.Parse(element.GetRawText())
        };
    }

    private static LanguageDocument ParseLang(string text)
    {
        var entries = new List<LanguageEntry>();
        var lines = new List<LangLine>();

        foreach (var rawLine in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var trimmed = rawLine.TrimStart();
            if (trimmed.Length == 0 || trimmed.StartsWith('#') || trimmed.StartsWith('!'))
            {
                lines.Add(LangLine.Other(rawLine));
                continue;
            }

            var separator = rawLine.IndexOf('=');
            if (separator <= 0)
            {
                lines.Add(LangLine.Other(rawLine));
                continue;
            }

            var key = rawLine[..separator].Trim();
            var value = rawLine[(separator + 1)..];
            entries.Add(new LanguageEntry(key, value));
            lines.Add(LangLine.Value(key));
        }

        return new LanguageDocument("lang", "lang", entries, null, lines);
    }

    /// <summary>
    /// 翻訳結果を反映したテキストを生成します。<paramref name="values"/> にないキーは元の値を維持します。
    /// </summary>
    public string Serialize(IReadOnlyDictionary<string, string> values)
    {
        if (_jsonRoot is not null)
        {
            var root = (JsonObject)_jsonRoot.DeepClone();
            foreach (var pair in values)
            {
                root[pair.Key] = JsonValue.Create(pair.Value);
            }

            return root.ToJsonString(WriteOptions) + Environment.NewLine;
        }

        var builder = new StringBuilder();
        foreach (var line in _langLines!)
        {
            if (line.Key is null)
            {
                builder.Append(line.RawText);
            }
            else
            {
                var value = values.TryGetValue(line.Key, out var translated) ? translated : string.Empty;
                builder.Append(line.Key).Append('=').Append(value);
            }

            builder.Append('\n');
        }

        return builder.ToString();
    }
}

public sealed record LanguageEntry(string Key, string Value);

internal sealed class LangLine
{
    private LangLine(string? key, string rawText)
    {
        Key = key;
        RawText = rawText;
    }

    public string? Key { get; }

    public string RawText { get; }

    public static LangLine Value(string key) => new(key, string.Empty);

    public static LangLine Other(string rawText) => new(null, rawText);
}
