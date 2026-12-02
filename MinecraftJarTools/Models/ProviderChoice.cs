namespace MinecraftJarTools.Models;

public enum TranslationProviderKind
{
    GoogleWeb,
    GoogleCloud,
    DeepL,
    AzureTranslator,
    LibreTranslate,
    MyMemory
}

public sealed class ProviderChoice
{
    public ProviderChoice(TranslationProviderKind kind, string display)
    {
        Kind = kind;
        Display = display;
    }

    public TranslationProviderKind Kind { get; }

    public string Display { get; }

    public override string ToString() => Display;
}
