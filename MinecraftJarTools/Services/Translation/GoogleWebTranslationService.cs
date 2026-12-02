using System.Text;
using System.Text.Json;
using MinecraftJarTools.Models;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// Google 翻訳の Web エンドポイントを利用します。API キーは不要です。
/// 非公式のため、大量のリクエストでは制限されることがあります。
/// </summary>
public sealed class GoogleWebTranslationService : TranslationServiceBase
{
    public GoogleWebTranslationService(HttpClient httpClient)
        : base(httpClient)
    {
    }

    public override string DisplayName => "Google 翻訳 (無料 Web)";

    public override int MaxBatchSize => 1;

    public override int MaxConcurrency => 3;

    protected override async Task<IReadOnlyList<string>> TranslateBatchCoreAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        var source = string.IsNullOrWhiteSpace(sourceLanguage) ? "auto" : LanguageCodes.ToGoogle(sourceLanguage);
        var target = LanguageCodes.ToGoogle(targetLanguage);
        var text = texts[0];

        var url = "https://translate.googleapis.com/translate_a/single" +
                  $"?client=gtx&sl={Uri.EscapeDataString(source)}" +
                  $"&tl={Uri.EscapeDataString(target)}" +
                  "&dt=t" +
                  $"&q={Uri.EscapeDataString(text)}";

        using var response = await HttpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            {
                throw new TranslationException("Google 翻訳の応答を解析できませんでした。", isFatal: false);
            }

            var builder = new StringBuilder();
            var segments = root[0];
            if (segments.ValueKind == JsonValueKind.Array)
            {
                foreach (var segment in segments.EnumerateArray())
                {
                    if (segment.ValueKind == JsonValueKind.Array &&
                        segment.GetArrayLength() > 0 &&
                        segment[0].ValueKind == JsonValueKind.String)
                    {
                        builder.Append(segment[0].GetString());
                    }
                }
            }

            if (builder.Length == 0)
            {
                throw new TranslationException("Google 翻訳から空の結果が返されました。", isFatal: false);
            }

            return new[] { builder.ToString() };
        }
        catch (JsonException ex)
        {
            throw new TranslationException("Google 翻訳の応答が JSON ではありませんでした。", isFatal: false, innerException: ex);
        }
    }
}
