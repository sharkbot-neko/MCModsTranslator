using System.Text;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// Azure AI Translator を利用します。キーとリージョンが必要です。
/// </summary>
public sealed class AzureTranslatorService : TranslationServiceBase
{
    private const int MaxRequestCharacters = 40_000;
    private readonly string _apiKey;
    private readonly string _region;
    private readonly string _endpoint;

    public AzureTranslatorService(HttpClient httpClient, string apiKey, string region)
        : base(httpClient)
    {
        _apiKey = apiKey.Trim();
        _region = region.Trim();
        _endpoint = "https://api.cognitive.microsofttranslator.com";
    }

    public override string DisplayName => "Microsoft Translator (Azure)";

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

        var url = _endpoint + "/translate?api-version=3.0" +
                  $"&to={Uri.EscapeDataString(LanguageCodes.ToAzure(targetLanguage))}";
        if (!string.IsNullOrWhiteSpace(sourceLanguage))
        {
            url += $"&from={Uri.EscapeDataString(LanguageCodes.ToAzure(sourceLanguage))}";
        }

        var payload = JsonSerializer.Serialize(texts.Select(text => new { Text = text }));
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Key", _apiKey);
        if (!string.IsNullOrWhiteSpace(_region))
        {
            request.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Region", _region);
        }

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new TranslationException("Azure Translator の応答を解析できませんでした。", isFatal: false);
            }

            var results = new List<string>(texts.Count);
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.TryGetProperty("translations", out var translations) &&
                    translations.ValueKind == JsonValueKind.Array &&
                    translations.GetArrayLength() > 0 &&
                    translations[0].TryGetProperty("text", out var textElement) &&
                    textElement.ValueKind == JsonValueKind.String)
                {
                    results.Add(textElement.GetString() ?? string.Empty);
                }
            }

            if (results.Count != texts.Count)
            {
                throw new TranslationException("Azure Translator の翻訳結果数がリクエストと一致しませんでした。", isFatal: false);
            }

            return results;
        }
        catch (JsonException ex)
        {
            throw new TranslationException("Azure Translator の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
