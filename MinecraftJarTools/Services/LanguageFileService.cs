using System.IO.Compression;

namespace MinecraftJarTools.Services;

using MinecraftJarTools.Models;

public static class LanguageFileService
{
    private static readonly System.Text.RegularExpressions.Regex LangPathPattern = new(
        @"^assets/(?<namespace>[^/]+)/lang/(?<language>[A-Za-z0-9_\-]+)\.(?<extension>json|lang)$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// JAR 内の言語ファイルを列挙します。
    /// </summary>
    public static IReadOnlyList<LangFileEntry> ScanJar(string jarPath)
    {
        if (!File.Exists(jarPath))
        {
            throw new FileNotFoundException("JAR ファイルが見つかりません。", jarPath);
        }

        using var archive = ZipFile.OpenRead(jarPath);
        var entries = new List<LangFileEntry>();

        foreach (var entry in archive.Entries)
        {
            var match = LangPathPattern.Match(entry.FullName);
            if (!match.Success)
            {
                continue;
            }

            entries.Add(new LangFileEntry(
                entry.FullName,
                match.Groups["namespace"].Value,
                match.Groups["language"].Value.ToLowerInvariant(),
                match.Groups["extension"].Value.ToLowerInvariant(),
                entry.Length));
        }

        return entries
            .OrderBy(entry => entry.Namespace, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Language, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Extension, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// JAR から言語ファイルを読み込みます。
    /// </summary>
    public static LanguageDocument LoadDocument(string jarPath, string entryName)
    {
        using var archive = ZipFile.OpenRead(jarPath);
        var entry = archive.GetEntry(entryName)
            ?? throw new InvalidDataException($"JAR 内に {entryName} が見つかりません。");

        using var stream = entry.Open();
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var extension = Path.GetExtension(entryName).TrimStart('.');
        return LanguageDocument.Parse(text, extension);
    }

    /// <summary>
    /// 指定したエントリを差し替えた新しい JAR を書き出します。元の JAR は変更しません。
    /// </summary>
    public static void WriteTranslatedJar(string sourceJarPath, string entryName, string content, string outputJarPath)
    {
        var sourceFullPath = Path.GetFullPath(sourceJarPath);
        var outputFullPath = Path.GetFullPath(outputJarPath);

        if (string.Equals(sourceFullPath, outputFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("元の JAR と同じファイルには保存できません。別の名前を指定してください。");
        }

        var tempPath = outputFullPath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            var outputDirectory = Path.GetDirectoryName(outputFullPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            File.Copy(sourceFullPath, tempPath, overwrite: true);

            using (var archive = ZipFile.Open(tempPath, ZipArchiveMode.Update))
            {
                archive.GetEntry(entryName)?.Delete();

                var newEntry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                using var stream = newEntry.Open();
                using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                writer.Write(content);
            }

            File.Move(tempPath, outputFullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // 一時ファイルの削除失敗は無視します。
                }
            }
        }
    }
}
