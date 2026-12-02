namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// 1 回のリクエストで翻訳するサービスを表します。
/// </summary>
public interface ITranslationService
{
    string DisplayName { get; }

    /// <summary>1 リクエストに含められる最大件数。</summary>
    int MaxBatchSize { get; }

    /// <summary>同時に実行するリクエスト数の上限。</summary>
    int MaxConcurrency { get; }

    Task<IReadOnlyList<string>> TranslateBatchAsync(
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken);
}
