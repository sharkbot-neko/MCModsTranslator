using System.Net;
using System.Text;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// Google Cloud Translation API (v2) を利用します。API キーが必要です。
/// </summary>
public sealed class GoogleCloudTranslationService : TranslationServiceBase
{
    private const int MaxRequestCharacters = 40_000;
    private readonly string _apiKey;

    public GoogleCloudTranslationService(HttpClient httpClient, string apiKey)
        : base(httpClient)
    {
        _apiKey = apiKey.Trim();
    }

    public override string DisplayName => "Google Cloud Translation";

    public override int MaxBatchSize => 25;

    public override int MaxConcurrency => 4;

    protected override async Task<IReadOnlyList<string>> TranslateBatchCoreAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        if (texts.Count > 1 && texts.Sum(text => text.Length) > MaxRequestCharacters)
        {
            var half = texts.Count / 2;
            var first = await TranslateBatchCoreAsync(texts.Take(half).ToList(), sourceLanguage, targetLanguage, cancellationToken)
                .ConfigureAwait(false);
            var second = await TranslateBatchCoreAsync(texts.Skip(half).ToList(), sourceLanguage, targetLanguage, cancellationToken)
                .ConfigureAwait(false);
            return first.Concat(second).ToList();
        }

        var payload = new Dictionary<string, object>
        {
            ["q"] = texts,
            ["target"] = LanguageCodes.ToGoogleCloud(targetLanguage),
            ["format"] = "text"
        };

        if (!string.IsNullOrWhiteSpace(sourceLanguage))
        {
            payload["source"] = LanguageCodes.ToGoogleCloud(sourceLanguage);
        }

        var url = "https://translation.googleapis.com/language/translate/v2" +
                  $"?key={Uri.EscapeDataString(_apiKey)}";
        var json = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("data", out var data) ||
                !data.TryGetProperty("translations", out var translations) ||
                translations.ValueKind != JsonValueKind.Array)
            {
                throw new TranslationException("Google Cloud Translation の応答を解析できませんでした。", isFatal: false);
            }

            var results = new List<string>(texts.Count);
            foreach (var item in translations.EnumerateArray())
            {
                if (item.TryGetProperty("translatedText", out var translatedElement) &&
                    translatedElement.ValueKind == JsonValueKind.String)
                {
                    results.Add(WebUtility.HtmlDecode(translatedElement.GetString() ?? string.Empty));
                }
            }

            if (results.Count != texts.Count)
            {
                throw new TranslationException("Google Cloud Translation の翻訳結果数がリクエストと一致しませんでした。", isFatal: false);
            }

            return results;
        }
        catch (JsonException ex)
        {
            throw new TranslationException("Google Cloud Translation の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
