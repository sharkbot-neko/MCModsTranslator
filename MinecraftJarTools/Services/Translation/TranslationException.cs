namespace MinecraftJarTools.Services.Translation;

public sealed class TranslationException : Exception
{
    public TranslationException(string message, bool isFatal = false, TimeSpan? retryAfter = null, Exception? innerException = null)
        : base(message, innerException)
    {
        IsFatal = isFatal;
        RetryAfter = retryAfter;
    }

    /// <summary>再試行しても成功しないエラー (認証失敗など)。</summary>
    public bool IsFatal { get; }

    public TimeSpan? RetryAfter { get; }
}
