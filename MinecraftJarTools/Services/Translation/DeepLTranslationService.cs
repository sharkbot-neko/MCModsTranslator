using System.Text;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// DeepL API (Free / Pro) を利用します。キーが ":fx" で終わる場合は Free API と判定します。
/// </summary>
public sealed class DeepLTranslationService : TranslationServiceBase
{
    private const int MaxRequestCharacters = 100_000;
    private readonly string _apiKey;
    private readonly string _endpoint;

    public DeepLTranslationService(HttpClient httpClient, string apiKey)
        : base(httpClient)
    {
        _apiKey = apiKey.Trim();
        _endpoint = _apiKey.EndsWith(":fx", StringComparison.OrdinalIgnoreCase)
            ? "https://api-free.deepl.com/v2/translate"
            : "https://api.deepl.com/v2/translate";
    }

    public override string DisplayName => "DeepL";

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

        var pairs = new List<KeyValuePair<string, string>>(texts.Count * 3 + 3)
        {
            new("target_lang", LanguageCodes.ToDeepLTarget(targetLanguage)),
            new("preserve_formatting", "1")
        };

        if (!string.IsNullOrWhiteSpace(sourceLanguage))
        {
            pairs.Add(new KeyValuePair<string, string>("source_lang", LanguageCodes.ToDeepLSource(sourceLanguage)));
        }

        foreach (var text in texts)
        {
            pairs.Add(new KeyValuePair<string, string>("text", text));
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new FormUrlEncodedContent(pairs)
        };
        request.Headers.TryAddWithoutValidation("Authorization", "DeepL-Auth-Key " + _apiKey);

        using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("translations", out var translations) ||
                translations.ValueKind != JsonValueKind.Array)
            {
                throw new TranslationException("DeepL の応答を解析できませんでした。", isFatal: false);
            }

            var results = new List<string>(texts.Count);
            foreach (var item in translations.EnumerateArray())
            {
                if (item.TryGetProperty("text", out var textElement) && textElement.ValueKind == JsonValueKind.String)
                {
                    results.Add(textElement.GetString() ?? string.Empty);
                }
            }

            if (results.Count != texts.Count)
            {
                throw new TranslationException("DeepL の翻訳結果数がリクエストと一致しませんでした。", isFatal: false);
            }

            return results;
        }
        catch (JsonException ex)
        {
            throw new TranslationException("DeepL の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
