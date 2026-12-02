using System.Net;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// MyMemory の無料 API を利用します。API キーは不要ですが、1 日の文字数に上限があります。
/// </summary>
public sealed class MyMemoryTranslationService : TranslationServiceBase
{
    private readonly string _email;

    public MyMemoryTranslationService(HttpClient httpClient, string email)
        : base(httpClient)
    {
        _email = email.Trim();
    }

    public override string DisplayName => "MyMemory (無料)";

    public override int MaxBatchSize => 1;

    public override int MaxConcurrency => 2;

    protected override async Task<IReadOnlyList<string>> TranslateBatchCoreAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        var source = LanguageCodes.ToMyMemory(sourceLanguage);
        var target = LanguageCodes.ToMyMemory(targetLanguage);
        var url = "https://api.mymemory.translated.net/get" +
                  $"?q={Uri.EscapeDataString(texts[0])}" +
                  $"&langpair={Uri.EscapeDataString(source + "|" + target)}";
        if (!string.IsNullOrWhiteSpace(_email))
        {
            url += $"&de={Uri.EscapeDataString(_email)}";
        }

        using var response = await HttpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("responseStatus", out var responseStatus))
            {
                var statusText = responseStatus.ValueKind == JsonValueKind.Number
                    ? responseStatus.GetInt32().ToString()
                    : responseStatus.GetString() ?? string.Empty;
                if (statusText != "200" && !statusText.StartsWith("2", StringComparison.Ordinal))
                {
                    var details = root.TryGetProperty("responseDetails", out var detailElement)
                        ? detailElement.GetString()
                        : null;
                    var isRateLimit = statusText == "429";
                    throw new TranslationException(
                        $"MyMemory がエラーを返しました: {statusText} {details}".Trim(),
                        isFatal: !isRateLimit);
                }
            }

            if (!root.TryGetProperty("responseData", out var responseData) ||
                !responseData.TryGetProperty("translatedText", out var translatedElement) ||
                translatedElement.ValueKind != JsonValueKind.String)
            {
                throw new TranslationException("MyMemory の応答を解析できませんでした。", isFatal: false);
            }

            var translated = WebUtility.HtmlDecode(translatedElement.GetString() ?? string.Empty);
            if (string.IsNullOrWhiteSpace(translated))
            {
                throw new TranslationException("MyMemory から空の結果が返されました。", isFatal: false);
            }

            return new[] { translated };
        }
        catch (JsonException ex)
        {
            throw new TranslationException("MyMemory の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
