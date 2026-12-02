namespace MinecraftJarTools.Models;

public sealed record LanguageOption(string Code, string Display)
{
    public override string ToString() => $"{Code} - {Display}";
}
