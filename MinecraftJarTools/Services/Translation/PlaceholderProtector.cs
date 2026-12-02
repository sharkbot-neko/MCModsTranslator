using System.Text.RegularExpressions;

namespace MinecraftJarTools.Services.Translation;

/// <summary>
/// 翻訳に送る前に、Minecraft の書式コードやプレースホルダー、改行を退避します。
/// 翻訳後に元へ戻し、欠落があれば警告できるようにします。
/// </summary>
public static class PlaceholderProtector
{
    private static readonly Regex MaskPattern = new(
        @"%(?:\d+\$)?[-#+ 0,(<]*\d*(?:\.\d+)?[tT]?[A-Za-z%]" +
        @"|§[0-9A-FK-ORa-fk-orxX]" +
        @"|%\([^)]+\)[sdif]" +
        @"|\$\{[^{}]*\}" +
        @"|\{[^{}]*\}" +
        @"|</?[A-Za-z][^>]*>" +
        @"|https?://[^\s]+" +
        @"|\r\n|\r|\n",
        RegexOptions.Compiled);

    private static readonly Regex LetterPattern = new(@"\p{L}", RegexOptions.Compiled);

    public static ProtectedText Protect(string input)
    {
        input ??= string.Empty;

        var start = 0;
        while (start < input.Length && (input[start] == ' ' || input[start] == '\t'))
        {
            start++;
        }

        var end = input.Length;
        while (end > start && (input[end - 1] == ' ' || input[end - 1] == '\t'))
        {
            end--;
        }

        var leading = input[..start];
        var trailing = input[end..];
        var core = input[start..end];
        if (core.Length == 0)
        {
            return new ProtectedText(input, string.Empty, leading, trailing, Array.Empty<MaskedToken>(), hasTranslatableContent: false);
        }

        var tokens = new List<MaskedToken>();
        var masked = MaskPattern.Replace(core, match =>
        {
            var index = tokens.Count;
            var token = $"[[MJTPH{index}]]";
            tokens.Add(new MaskedToken(index, match.Value));
            return token;
        });

        var withoutTokens = MaskPattern.Replace(core, string.Empty);
        var hasContent = LetterPattern.IsMatch(withoutTokens);
        return new ProtectedText(input, masked, leading, trailing, tokens, hasContent);
    }
}

public sealed class ProtectedText
{
    private readonly IReadOnlyList<MaskedToken> _tokens;

    internal ProtectedText(
        string original,
        string text,
        string leadingWhitespace,
        string trailingWhitespace,
        IReadOnlyList<MaskedToken> tokens,
        bool hasTranslatableContent)
    {
        Original = original;
        Text = text;
        LeadingWhitespace = leadingWhitespace;
        TrailingWhitespace = trailingWhitespace;
        _tokens = tokens;
        HasTranslatableContent = hasTranslatableContent;
    }

    public string Original { get; }

    /// <summary>プレースホルダーをトークンに置き換えた、サービスへ送る文字列。</summary>
    public string Text { get; }

    public string LeadingWhitespace { get; }

    public string TrailingWhitespace { get; }

    public bool HasTranslatableContent { get; }

    public RestoreResult Restore(string? translated)
    {
        if (string.IsNullOrWhiteSpace(translated))
        {
            return new RestoreResult(Original, IsWarning: true, "翻訳サービスから空の結果が返されました。");
        }

        var text = translated.Trim();
        var missing = new List<string>();

        foreach (var token in _tokens)
        {
            var pattern = new Regex(
                @"\[\s*\[\s*MJTPH" + token.Index + @"\s*\]\s*\]",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (pattern.IsMatch(text))
            {
                text = pattern.Replace(text, _ => token.Value);
            }
            else
            {
                missing.Add(token.Value);
            }
        }

        var restored = LeadingWhitespace + text + TrailingWhitespace;
        if (missing.Count > 0)
        {
            var summary = string.Join(", ", missing.Take(5));
            if (missing.Count > 5)
            {
                summary += " …";
            }

            return new RestoreResult(restored, IsWarning: true, $"プレースホルダーを復元できませんでした: {summary}");
        }

        return new RestoreResult(restored, IsWarning: false, null);
    }
}

internal sealed record MaskedToken(int Index, string Value);

public sealed record RestoreResult(string Text, bool IsWarning, string? Detail);
