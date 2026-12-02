using System.Text;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// LibreTranslate (公開サーバーまたは自前サーバー) を利用します。
/// </summary>
public sealed class LibreTranslateService : TranslationServiceBase
{
    private readonly string _endpoint;
    private readonly string _apiKey;

    public LibreTranslateService(HttpClient httpClient, string baseUrl, string apiKey)
        : base(httpClient)
    {
        _endpoint = BuildEndpoint(baseUrl, "/translate");
        _apiKey = apiKey.Trim();
    }

    public override string DisplayName => "LibreTranslate";

    public override int MaxBatchSize => 20;

    public override int MaxConcurrency => 2;

    protected override async Task<IReadOnlyList<string>> TranslateBatchCoreAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        var source = string.IsNullOrWhiteSpace(sourceLanguage)
            ? "auto"
            : LanguageCodes.ToLibreTranslate(sourceLanguage);

        var payload = new Dictionary<string, object>
        {
            ["q"] = texts,
            ["source"] = source,
            ["target"] = LanguageCodes.ToLibreTranslate(targetLanguage),
            ["format"] = "text"
        };

        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            payload["api_key"] = _apiKey;
        }

        var json = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("translatedText", out var translated))
            {
                throw new TranslationException("LibreTranslate の応答を解析できませんでした。", isFatal: false);
            }

            if (translated.ValueKind == JsonValueKind.String)
            {
                var single = translated.GetString() ?? string.Empty;
                if (texts.Count == 1)
                {
                    return new[] { single };
                }

                throw new TranslationException("LibreTranslate が配列形式の翻訳結果を返しませんでした。サーバーのバージョンを確認してください。", isFatal: true);
            }

            if (translated.ValueKind != JsonValueKind.Array)
            {
                throw new TranslationException("LibreTranslate の応答を解析できませんでした。", isFatal: false);
            }

            var results = new List<string>(texts.Count);
            foreach (var item in translated.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    results.Add(item.GetString() ?? string.Empty);
                }
            }

            if (results.Count != texts.Count)
            {
                throw new TranslationException("LibreTranslate の翻訳結果数がリクエストと一致しませんでした。", isFatal: false);
            }

            return results;
        }
        catch (JsonException ex)
        {
            throw new TranslationException("LibreTranslate の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
