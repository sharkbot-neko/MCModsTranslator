namespace MinecraftJarTools.Models;

/// <summary>
/// JAR 内の言語ファイル 1 件を表します。
/// </summary>
public sealed class LangFileEntry
{
    public LangFileEntry(string entryName, string namespaceName, string language, string extension, long length)
    {
        EntryName = entryName;
        Namespace = namespaceName;
        Language = language;
        Extension = extension;
        Length = length;
    }

    /// <summary>JAR 内のフルパス (例: assets/examplemod/lang/en_us.json)。</summary>
    public string EntryName { get; }

    /// <summary>リソース名前空間 (例: examplemod)。</summary>
    public string Namespace { get; }

    /// <summary>Minecraft の言語コード (例: en_us)。</summary>
    public string Language { get; }

    /// <summary>拡張子 (json または lang)。</summary>
    public string Extension { get; }

    /// <summary>圧縮前のサイズ。</summary>
    public long Length { get; }

    public override string ToString()
    {
        return $"{Language}  —  {EntryName}  ({FormatSize(Length)})";
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.0} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }
}
