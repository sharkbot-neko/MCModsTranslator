using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MinecraftJarTools.Models;

/// <summary>
/// 翻訳結果グリッドの 1 行です。
/// </summary>
public sealed class TranslationRow : INotifyPropertyChanged
{
    private bool _include = true;
    private string _targetText = string.Empty;
    private string _status = TranslationStatuses.Pending;

    public TranslationRow(string key, string sourceText)
    {
        Key = key;
        SourceText = sourceText;
    }

    public string Key { get; }

    public string SourceText { get; }

    public bool Include
    {
        get => _include;
        set
        {
            if (_include == value)
            {
                return;
            }

            _include = value;
            OnPropertyChanged();
        }
    }

    public string TargetText
    {
        get => _targetText;
        set
        {
            if (_targetText == value)
            {
                return;
            }

            _targetText = value;
            OnPropertyChanged();
        }
    }

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }

            _status = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// 適用時に書き込む値。翻訳が空、または失敗している場合は原文を使います。
    /// </summary>
    public string OutputText => string.IsNullOrWhiteSpace(TargetText) || TranslationStatuses.IsFailed(Status)
        ? SourceText
        : TargetText;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public static class TranslationStatuses
{
    public const string Pending = "未翻訳";
    public const string Translating = "翻訳中";
    public const string Success = "成功";
    public const string WarningPrefix = "要確認";
    public const string FailedPrefix = "失敗";
    public const string Edited = "手動編集";
    public const string Canceled = "キャンセル";

    public static bool IsFailed(string status) => status.StartsWith(FailedPrefix, StringComparison.Ordinal);

    public static bool IsSuccessful(string status) =>
        status == Success || status == Edited || status.StartsWith(WarningPrefix, StringComparison.Ordinal);
}
