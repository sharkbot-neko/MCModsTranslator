using System.Net;

namespace MinecraftJarTools.Services.Translation;

public abstract class TranslationServiceBase : ITranslationService
{
    private const int MaxAttempts = 3;

    protected TranslationServiceBase(HttpClient httpClient)
    {
        HttpClient = httpClient;
    }

    protected HttpClient HttpClient { get; }

    public abstract string DisplayName { get; }

    public abstract int MaxBatchSize { get; }

    public virtual int MaxConcurrency => 3;

    public async Task<IReadOnlyList<string>> TranslateBatchAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        if (texts.Count == 0)
        {
            return Array.Empty<string>();
        }

        if (texts.Count > MaxBatchSize)
        {
            throw new ArgumentException($"1 回のリクエストは最大 {MaxBatchSize} 件です。", nameof(texts));
        }

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await TranslateBatchCoreAsync(texts, sourceLanguage, targetLanguage, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (TranslationException ex) when (!ex.IsFatal && attempt < MaxAttempts - 1)
            {
                await Task.Delay(GetDelay(ex.RetryAfter, attempt), cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException) when (attempt < MaxAttempts - 1)
            {
                await Task.Delay(GetDelay(null, attempt), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < MaxAttempts - 1)
            {
                // HttpClient のタイムアウト。再試行します。
                await Task.Delay(GetDelay(null, attempt), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    protected abstract Task<IReadOnlyList<string>> TranslateBatchCoreAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken);

    protected static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = string.Empty;
        try
        {
            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // エラー本文が取得できなくても処理を続けます。
        }

        var status = (int)response.StatusCode;
        var detail = Truncate(body.Trim(), 280);
        var detailSuffix = string.IsNullOrWhiteSpace(detail) ? string.Empty : $"\n詳細: {detail}";

        if (status == 429)
        {
            throw new TranslationException(
                $"翻訳サービスのリクエスト上限に達しました (HTTP 429)。しばらく待ってから再試行します。{detailSuffix}",
                isFatal: false,
                retryAfter: GetRetryAfter(response));
        }

        if (status is >= 500 and <= 599)
        {
            throw new TranslationException(
                $"翻訳サービスで一時的なエラーが発生しました (HTTP {status})。{detailSuffix}",
                isFatal: false);
        }

        if (status is 408 or 425)
        {
            throw new TranslationException(
                $"翻訳サービスへの接続がタイムアウトしました (HTTP {status})。{detailSuffix}",
                isFatal: false);
        }

        if (status is 401 or 403)
        {
            throw new TranslationException(
                $"認証に失敗しました (HTTP {status})。API キーやアクセス権を確認してください。{detailSuffix}",
                isFatal: true);
        }

        if (status == 456)
        {
            throw new TranslationException(
                $"翻訳サービスの利用上限に達しました (HTTP 456)。{detailSuffix}",
                isFatal: true);
        }

        if (status == 404)
        {
            throw new TranslationException(
                $"API の URL が見つかりません (HTTP 404)。URL の設定を確認してください。{detailSuffix}",
                isFatal: true);
        }

        if (status == 400)
        {
            throw new TranslationException(
                $"翻訳リクエストが拒否されました (HTTP 400)。API キー・言語コード・URL を確認してください。{detailSuffix}",
                isFatal: true);
        }

        throw new TranslationException(
            $"翻訳サービスからエラーが返されました (HTTP {status})。{detailSuffix}",
            isFatal: true);
    }

    protected static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength] + "…";
    }

    protected static string BuildEndpoint(string baseUrl, string pathSuffix)
    {
        var url = baseUrl.Trim();
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            url = "https://" + url;
        }

        url = url.TrimEnd('/');
        return url.EndsWith(pathSuffix, StringComparison.OrdinalIgnoreCase) ? url : url + pathSuffix;
    }

    private static TimeSpan GetDelay(TimeSpan? retryAfter, int attempt)
    {
        var delay = retryAfter ?? TimeSpan.FromMilliseconds(700 * Math.Pow(2, attempt));
        var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 250));
        delay += jitter;

        if (delay > TimeSpan.FromSeconds(8))
        {
            delay = TimeSpan.FromSeconds(8);
        }

        return delay;
    }

    private static TimeSpan? GetRetryAfter(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;
        if (retryAfter?.Delta is { } delta)
        {
            return delta;
        }

        if (retryAfter?.Date is { } date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero && wait < TimeSpan.FromMinutes(2))
            {
                return wait;
            }
        }

        return null;
    }
}
