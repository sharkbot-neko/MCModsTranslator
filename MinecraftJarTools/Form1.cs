using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using MinecraftJarTools.Models;
using MinecraftJarTools.Services;
using MinecraftJarTools.Services.Translation;

namespace MinecraftJarTools;

public partial class Form1 : Form
{
    private static readonly Regex LanguageCodePattern = new("^[a-z0-9_\\-]+$", RegexOptions.Compiled);

    private readonly BindingList<TranslationRow> _rows = new();
    private readonly TranslationEngine _engine = new();
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(45) };
    private readonly AppSettingsData _settings;
    private readonly Dictionary<string, string> _extraSettings;
    private readonly Dictionary<string, string> _apiKeys = new(StringComparer.OrdinalIgnoreCase);

    private List<TranslationRow> _activeRows = new();
    private CancellationTokenSource? _translationCts;
    private string? _jarPath;
    private LangFileEntry? _currentFile;
    private LanguageDocument? _document;
    private string _sourceLanguage = string.Empty;
    private TranslationProviderKind? _activeProvider;
    private bool _suppressFileSelection;
    private bool _suppressProviderChange;
    private bool _suppressGridEvents;
    private bool _busy;
    private bool _hasUnsavedTranslations;
    private int _progressTotal;
    private int _progressDone;

    public Form1()
    {
        InitializeComponent();

        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MinecraftJarTools/1.0");
        _settings = AppSettings.Load();
        _extraSettings = new Dictionary<string, string>(
            _settings.ExtraSettings ?? new Dictionary<string, string>(),
            StringComparer.OrdinalIgnoreCase);

        InitializeTargetLanguages();
        InitializeProviders();

        // 子コントロールの上にドロップしても JAR を受け取れるようにします。
        foreach (var dropTarget in new Control[] { grid, modPath, settingsGroup, statusLabel })
        {
            dropTarget.AllowDrop = true;
            dropTarget.DragEnter += Form1_DragEnter;
            dropTarget.DragDrop += Form1_DragDrop;
        }

        grid.DataSource = _rows;
        UpdateProviderUi();
        UpdateStats();
    }

    private void ReplaceRows(IEnumerable<TranslationRow> rows)
    {
        _suppressGridEvents = true;
        _rows.RaiseListChangedEvents = false;
        try
        {
            _rows.Clear();
            foreach (var row in rows)
            {
                _rows.Add(row);
            }
        }
        finally
        {
            _rows.RaiseListChangedEvents = true;
            _suppressGridEvents = false;
        }

        _rows.ResetBindings();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        var workingArea = Screen.FromControl(this).WorkingArea;
        if (Height > workingArea.Height - 16)
        {
            Height = Math.Max(MinimumSize.Height, workingArea.Height - 16);
        }

        if (Width > workingArea.Width - 16)
        {
            Width = Math.Max(MinimumSize.Width, workingArea.Width - 16);
        }
    }

    private void InitializeTargetLanguages()
    {
        foreach (var option in LanguageCatalog.All)
        {
            targetLangCombo.Items.Add(option);
        }

        SetTargetLanguage(_settings.TargetLanguage);
        retranslateAllCheck.Checked = _settings.RetranslateAll;
        targetLangCombo.DropDownWidth = 280;
    }

    private void InitializeProviders()
    {
        _suppressProviderChange = true;
        serviceCombo.Items.Clear();
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.GoogleWeb, "Google 翻訳 (無料 Web)"));
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.GoogleCloud, "Google Cloud Translation (APIキー)"));
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.DeepL, "DeepL"));
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.AzureTranslator, "Microsoft Translator (Azure)"));
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.LibreTranslate, "LibreTranslate"));
        serviceCombo.Items.Add(new ProviderChoice(TranslationProviderKind.MyMemory, "MyMemory (無料)"));

        var index = 0;
        if (Enum.TryParse<TranslationProviderKind>(_settings.Provider, ignoreCase: true, out var savedKind))
        {
            for (var i = 0; i < serviceCombo.Items.Count; i++)
            {
                if (serviceCombo.Items[i] is ProviderChoice choice && choice.Kind == savedKind)
                {
                    index = i;
                    break;
                }
            }
        }

        serviceCombo.SelectedIndex = index;
        serviceCombo.DropDownWidth = 300;
        _suppressProviderChange = false;
        _activeProvider = GetSelectedProvider()?.Kind;
        LoadProviderInputs();
    }

    private void SetTargetLanguage(string code)
    {
        var option = LanguageCatalog.Find(code);
        if (option is not null)
        {
            targetLangCombo.SelectedItem = option;
        }
        else
        {
            targetLangCombo.Text = code;
        }
    }

    private string GetTargetLanguage()
    {
        return LanguageCodes.NormalizeMinecraft(targetLangCombo.Text);
    }

    private ProviderChoice? GetSelectedProvider()
    {
        return serviceCombo.SelectedItem as ProviderChoice;
    }

    private void LoadProviderInputs()
    {
        if (_activeProvider is not { } kind)
        {
            return;
        }

        var key = kind.ToString();
        apiKeyBox.Text = _apiKeys.TryGetValue(key, out var apiKey) ? apiKey : string.Empty;
        extraBox.Text = _extraSettings.TryGetValue(key, out var extra) ? extra : GetDefaultExtra(kind);
        apiKeyBox.UseSystemPasswordChar = !showKeyCheck.Checked;
    }

    private void SaveProviderInputs()
    {
        if (_activeProvider is not { } kind)
        {
            return;
        }

        var key = kind.ToString();
        _extraSettings[key] = extraBox.Text;
        _apiKeys[key] = apiKeyBox.Text;
    }

    private static string GetDefaultExtra(TranslationProviderKind kind)
    {
        return kind switch
        {
            TranslationProviderKind.LibreTranslate => "http://localhost:5000",
            _ => string.Empty
        };
    }

    private void UpdateProviderUi()
    {
        if (_activeProvider is not { } kind)
        {
            return;
        }

        var apiKeyAllowed = kind is not (TranslationProviderKind.GoogleWeb or TranslationProviderKind.MyMemory);
        var extraAllowed = kind is TranslationProviderKind.AzureTranslator or TranslationProviderKind.LibreTranslate or TranslationProviderKind.MyMemory;

        lblApiKey.Text = kind == TranslationProviderKind.LibreTranslate ? "APIキー (任意):" : "APIキー:";
        lblExtra.Text = kind switch
        {
            TranslationProviderKind.AzureTranslator => "リージョン:",
            TranslationProviderKind.LibreTranslate => "URL:",
            TranslationProviderKind.MyMemory => "メール (任意):",
            _ => "追加設定:"
        };

        hintLabel.Text = kind switch
        {
            TranslationProviderKind.GoogleWeb =>
                "API キー不要。Google 翻訳の Web エンドポイントを利用します。大量の翻訳では制限される場合があります。",
            TranslationProviderKind.GoogleCloud =>
                "Google Cloud Translation API (v2) の API キーを入力してください。",
            TranslationProviderKind.DeepL =>
                "DeepL API キーを入力してください。無料版のキーは末尾が :fx です（自動判別）。",
            TranslationProviderKind.AzureTranslator =>
                "Azure AI Translator のキーとリージョン（例: japaneast）を入力してください。",
            TranslationProviderKind.LibreTranslate =>
                "LibreTranslate サーバーの URL（例: http://localhost:5000）と、必要なら API キーを入力してください。",
            TranslationProviderKind.MyMemory =>
                "API キー不要。メールアドレスを入力すると 1 日の利用上限が増えます（任意）。",
            _ => string.Empty
        };

        extraBox.PlaceholderText = kind switch
        {
            TranslationProviderKind.AzureTranslator => "例: japaneast",
            TranslationProviderKind.LibreTranslate => "例: https://libretranslate.com",
            TranslationProviderKind.MyMemory => "例: you@example.com",
            _ => string.Empty
        };

        if (!apiKeyAllowed)
        {
            showKeyCheck.Checked = false;
        }

        apiKeyBox.Enabled = !_busy && apiKeyAllowed;
        extraBox.Enabled = !_busy && extraAllowed;
        showKeyCheck.Enabled = !_busy && apiKeyAllowed;
        apiKeyBox.UseSystemPasswordChar = !showKeyCheck.Checked;
    }

    private void UpdateStats()
    {
        if (_suppressGridEvents)
        {
            return;
        }

        var total = _rows.Count;
        var included = _rows.Count(row => row.Include);
        var success = _rows.Count(row => row.Include &&
            (row.Status == TranslationStatuses.Success || row.Status == TranslationStatuses.Edited));
        var warning = _rows.Count(row => row.Include &&
            row.Status.StartsWith(TranslationStatuses.WarningPrefix, StringComparison.Ordinal));
        var failed = _rows.Count(row => row.Include && TranslationStatuses.IsFailed(row.Status));
        var pending = Math.Max(0, included - success - warning - failed);

        var target = GetTargetLanguage();
        var info = _currentFile is null
            ? "JAR ファイルを開いてください。"
            : $"{_currentFile.EntryName}  |  翻訳元 {_sourceLanguage} → 翻訳先 {(string.IsNullOrWhiteSpace(target) ? "-" : target)}";

        statusLabel.Text = total == 0
            ? info
            : $"{info}  |  {total} 件 (対象 {included}) / 成功 {success} / 要確認 {warning} / 失敗 {failed} / 未翻訳 {pending}";

        var hasData = _document is not null && _rows.Count > 0;
        var hasTranslations = _rows.Any(row => !string.IsNullOrWhiteSpace(row.TargetText));
        translateButton.Enabled = !_busy && hasData;
        exportButton.Enabled = !_busy && hasData && hasTranslations;
        applyButton.Enabled = !_busy && hasData && hasTranslations;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UseWaitCursor = busy;
        openMods.Enabled = !busy;
        langFileCombo.Enabled = !busy;
        targetLangCombo.Enabled = !busy;
        serviceCombo.Enabled = !busy;
        retranslateAllCheck.Enabled = !busy;
        translateButton.Enabled = !busy;
        cancelButton.Enabled = busy;
        grid.ReadOnly = busy;
        UpdateProviderUi();

        if (busy)
        {
            exportButton.Enabled = false;
            applyButton.Enabled = false;
        }
        else
        {
            UpdateStats();
        }
    }

    private void UpdateProgressLabel()
    {
        var percent = _progressTotal <= 0 ? 0 : (int)Math.Round(_progressDone * 100.0 / _progressTotal);
        statusLabel.Text = $"翻訳中... {_progressDone} / {_progressTotal} 件 ({percent}%)";
    }

    private void ApplyTranslationResult(TranslationItemResult result)
    {
        if (result.Index < 0 || result.Index >= _activeRows.Count)
        {
            return;
        }

        var row = _activeRows[result.Index];
        switch (result.Outcome)
        {
            case TranslationOutcome.Success:
                row.TargetText = result.Text;
                row.Status = TranslationStatuses.Success;
                _hasUnsavedTranslations = true;
                break;

            case TranslationOutcome.Warning:
                row.TargetText = result.Text;
                row.Status = FormatDetailStatus(TranslationStatuses.WarningPrefix, result.Detail);
                _hasUnsavedTranslations = true;
                break;

            case TranslationOutcome.Failed:
                if (!string.IsNullOrWhiteSpace(row.TargetText))
                {
                    row.Status = FormatDetailStatus(
                        TranslationStatuses.WarningPrefix,
                        "再翻訳に失敗: " + (result.Detail ?? "不明なエラー"));
                }
                else
                {
                    row.Status = FormatDetailStatus(TranslationStatuses.FailedPrefix, result.Detail);
                }

                break;
        }

        _progressDone++;
        if (_progressTotal > 0)
        {
            progressBar.Value = Math.Min(progressBar.Maximum, _progressDone);
        }

        UpdateProgressLabel();
    }

    private static string FormatDetailStatus(string prefix, string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return prefix;
        }

        var text = detail.Trim();
        if (text.Length > 100)
        {
            text = text[..100] + "…";
        }

        return $"{prefix}（{text}）";
    }

    private void cancelButton_Click(object? sender, EventArgs e)
    {
        if (_translationCts is { IsCancellationRequested: false })
        {
            _translationCts.Cancel();
            cancelButton.Enabled = false;
            statusLabel.Text = "キャンセルしています...";
        }
    }

    private async void openMods_Click(object? sender, EventArgs e)
    {
        if (_busy || !ConfirmDiscardTranslations())
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Minecraft の JAR ファイルを選択してください",
            Filter = "JARファイル (*.jar)|*.jar|すべてのファイル (*.*)|*.*",
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(_jarPath))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(_jarPath) ?? string.Empty;
        }
        else if (Directory.Exists(_settings.LastJarDirectory))
        {
            dialog.InitialDirectory = _settings.LastJarDirectory;
        }
        else
        {
            dialog.InitialDirectory = @"C:\";
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            await LoadJarAsync(dialog.FileName);
        }
    }

    private async Task LoadJarAsync(string jarPath)
    {
        if (!File.Exists(jarPath))
        {
            MessageBox.Show(this, "ファイルが見つかりません。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        try
        {
            UseWaitCursor = true;
            statusLabel.Text = "JAR を読み込んでいます...";
            var entries = await Task.Run(() => LanguageFileService.ScanJar(jarPath));

            _jarPath = jarPath;
            modPath.Text = jarPath;
            _settings.LastJarDirectory = Path.GetDirectoryName(jarPath) ?? string.Empty;

            _document = null;
            _currentFile = null;
            _sourceLanguage = string.Empty;
            sourceLangLabel.Text = "-";
            _hasUnsavedTranslations = false;
            _activeRows = new List<TranslationRow>();
            progressBar.Value = 0;
            ReplaceRows(Array.Empty<TranslationRow>());

            _suppressFileSelection = true;
            langFileCombo.Items.Clear();
            foreach (var entry in entries)
            {
                langFileCombo.Items.Add(entry);
            }

            _suppressFileSelection = false;

            if (entries.Count == 0)
            {
                UpdateStats();
                MessageBox.Show(
                    this,
                    "この JAR には assets/<名前空間>/lang/ 配下の言語ファイル（JSON / LANG）が見つかりませんでした。",
                    "言語ファイルなし",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var preferred = entries.FirstOrDefault(entry =>
                                string.Equals(entry.Language, "en_us", StringComparison.OrdinalIgnoreCase))
                            ?? entries.FirstOrDefault(entry =>
                                entry.Language.StartsWith("en_", StringComparison.OrdinalIgnoreCase))
                            ?? entries[0];

            _suppressFileSelection = true;
            langFileCombo.SelectedItem = preferred;
            _suppressFileSelection = false;

            await LoadSelectedLangFileAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "JAR の読み込みに失敗しました。\n\n" + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStats();
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private async void langFileCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressFileSelection || _busy || _jarPath is null)
        {
            return;
        }

        if (!ConfirmDiscardTranslations())
        {
            _suppressFileSelection = true;
            langFileCombo.SelectedItem = _currentFile;
            _suppressFileSelection = false;
            return;
        }

        await LoadSelectedLangFileAsync();
    }

    private async Task LoadSelectedLangFileAsync()
    {
        if (_jarPath is null || langFileCombo.SelectedItem is not LangFileEntry entry)
        {
            return;
        }

        try
        {
            UseWaitCursor = true;
            statusLabel.Text = $"{entry.EntryName} を読み込んでいます...";

            var document = await Task.Run(() => LanguageFileService.LoadDocument(_jarPath, entry.EntryName));
            _document = document;
            _currentFile = entry;
            _sourceLanguage = LanguageCodes.NormalizeMinecraft(entry.Language);
            sourceLangLabel.Text = _sourceLanguage;

            ReplaceRows(document.Entries.Select(languageEntry =>
                new TranslationRow(languageEntry.Key, languageEntry.Value)));

            var target = GetTargetLanguage();
            if (string.IsNullOrWhiteSpace(target) ||
                string.Equals(target, _sourceLanguage, StringComparison.OrdinalIgnoreCase))
            {
                SetTargetLanguage(string.Equals(_sourceLanguage, "ja_jp", StringComparison.OrdinalIgnoreCase) ? "en_us" : "ja_jp");
            }

            _hasUnsavedTranslations = false;
            _activeRows = new List<TranslationRow>();
            progressBar.Value = 0;
            UpdateStats();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "言語ファイルの読み込みに失敗しました。\n\n" + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStats();
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private async void translateButton_Click(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return;
        }

        if (_jarPath is null || _currentFile is null || _document is null || _rows.Count == 0)
        {
            MessageBox.Show(this, "先に JAR と言語ファイルを読み込んでください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var provider = GetSelectedProvider();
        if (provider is null)
        {
            MessageBox.Show(this, "翻訳サービスを選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var target = GetTargetLanguage();
        if (!ValidateTargetLanguage(target))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_sourceLanguage))
        {
            MessageBox.Show(this, "翻訳元の言語コードを判別できませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var apiKey = apiKeyBox.Text.Trim();
        var extra = extraBox.Text.Trim();
        if (!ValidateProviderSettings(provider.Kind, apiKey, extra))
        {
            return;
        }

        var rows = GetRowsToTranslate();
        if (rows.Count == 0)
        {
            MessageBox.Show(
                this,
                "翻訳対象がありません。\n「すべて再翻訳する」をオンにすると、翻訳済みの項目も再翻訳できます。",
                "確認",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        if (string.Equals(_sourceLanguage, target, StringComparison.OrdinalIgnoreCase))
        {
            var answer = MessageBox.Show(
                this,
                "翻訳元と翻訳先が同じ言語コードです。このまま続行しますか？",
                "確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        var totalCharacters = rows.Sum(row => row.SourceText.Length);
        var warning = BuildServiceWarning(provider.Kind, rows.Count, totalCharacters);
        if (warning is not null)
        {
            var answer = MessageBox.Show(
                this,
                warning + "\n\n続行しますか？",
                "確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
            {
                return;
            }
        }

        SaveProviderInputs();

        _activeRows = rows;
        _progressTotal = rows.Count;
        _progressDone = 0;
        progressBar.Minimum = 0;
        progressBar.Maximum = Math.Max(1, _progressTotal);
        progressBar.Value = 0;

        foreach (var row in rows)
        {
            row.Status = TranslationStatuses.Translating;
        }

        SetBusy(true);
        UpdateProgressLabel();

        _translationCts = new CancellationTokenSource();
        var progress = new Progress<TranslationItemResult>(ApplyTranslationResult);

        try
        {
            var service = CreateTranslationService(provider, apiKey, extra);
            var texts = rows.Select(row => row.SourceText).ToList();
            var runResult = await _engine.TranslateAsync(service, texts, _sourceLanguage, target, progress, _translationCts.Token);

            foreach (var row in rows)
            {
                if (row.Status == TranslationStatuses.Translating)
                {
                    row.Status = runResult.Canceled ? TranslationStatuses.Canceled : TranslationStatuses.Pending;
                }
            }

            if (runResult.FatalError is not null)
            {
                MessageBox.Show(
                    this,
                    "翻訳を中止しました。\n\n" + runResult.FatalError.Message,
                    "翻訳エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            else if (runResult.Canceled)
            {
                statusLabel.Text = "翻訳をキャンセルしました。";
            }
        }
        catch (OperationCanceledException)
        {
            foreach (var row in rows)
            {
                if (row.Status == TranslationStatuses.Translating)
                {
                    row.Status = TranslationStatuses.Canceled;
                }
            }

            statusLabel.Text = "翻訳をキャンセルしました。";
        }
        catch (Exception ex)
        {
            foreach (var row in rows)
            {
                if (row.Status == TranslationStatuses.Translating)
                {
                    row.Status = FormatDetailStatus(TranslationStatuses.FailedPrefix, ex.Message);
                }
            }

            MessageBox.Show(this, "翻訳中にエラーが発生しました。\n\n" + ex.Message, "翻訳エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _translationCts?.Dispose();
            _translationCts = null;
            SetBusy(false);
            UpdateStats();
        }
    }

    private List<TranslationRow> GetRowsToTranslate()
    {
        var skipSuccessful = !retranslateAllCheck.Checked;
        return _rows
            .Where(row => row.Include)
            .Where(row => !skipSuccessful ||
                          !(TranslationStatuses.IsSuccessful(row.Status) && !string.IsNullOrWhiteSpace(row.TargetText)))
            .ToList();
    }

    private bool ValidateTargetLanguage(string target)
    {
        if (string.IsNullOrWhiteSpace(target) ||
            !target.Contains('_') ||
            !LanguageCodePattern.IsMatch(target))
        {
            MessageBox.Show(
                this,
                "翻訳先の言語コードが正しくありません。\n「ja_jp」や「en_us」のように指定してください。",
                "確認",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }

        return true;
    }

    private bool ValidateProviderSettings(TranslationProviderKind kind, string apiKey, string extra)
    {
        switch (kind)
        {
            case TranslationProviderKind.DeepL when string.IsNullOrWhiteSpace(apiKey):
                MessageBox.Show(this, "DeepL の API キーを入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;

            case TranslationProviderKind.GoogleCloud when string.IsNullOrWhiteSpace(apiKey):
                MessageBox.Show(this, "Google Cloud Translation の API キーを入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;

            case TranslationProviderKind.AzureTranslator when string.IsNullOrWhiteSpace(apiKey):
                MessageBox.Show(this, "Azure Translator の API キーを入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;

            case TranslationProviderKind.LibreTranslate when string.IsNullOrWhiteSpace(extra):
                MessageBox.Show(
                    this,
                    "LibreTranslate の URL を入力してください。\n例: http://localhost:5000",
                    "確認",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
        }

        return true;
    }

    private static string? BuildServiceWarning(TranslationProviderKind kind, int itemCount, int characterCount)
    {
        if (kind == TranslationProviderKind.GoogleWeb && itemCount > 300)
        {
            return $"Google の無料 Web エンドポイントで {itemCount} 件を翻訳します。\n" +
                   "大量のリクエストは制限（HTTP 429）される場合があり、完了まで時間がかかります。";
        }

        if (kind == TranslationProviderKind.MyMemory)
        {
            if (itemCount > 100 || characterCount > 4500)
            {
                return $"MyMemory の無料枠（1日あたりの文字数）を超える可能性があります。\n" +
                       $"対象 {itemCount} 件 / 約 {characterCount} 文字。\n" +
                       "メールアドレスを設定すると上限が増えます。";
            }
        }

        return null;
    }

    private ITranslationService CreateTranslationService(ProviderChoice provider, string apiKey, string extra)
    {
        return provider.Kind switch
        {
            TranslationProviderKind.GoogleWeb => new GoogleWebTranslationService(_httpClient),
            TranslationProviderKind.GoogleCloud => new GoogleCloudTranslationService(_httpClient, apiKey),
            TranslationProviderKind.DeepL => new DeepLTranslationService(_httpClient, apiKey),
            TranslationProviderKind.AzureTranslator => new AzureTranslatorService(_httpClient, apiKey, extra),
            TranslationProviderKind.LibreTranslate => new LibreTranslateService(_httpClient, extra, apiKey),
            TranslationProviderKind.MyMemory => new MyMemoryTranslationService(_httpClient, extra),
            _ => throw new InvalidOperationException("未対応の翻訳サービスです。")
        };
    }

    private async void exportButton_Click(object? sender, EventArgs e)
    {
        if (_document is null || _currentFile is null || _rows.Count == 0)
        {
            return;
        }

        var target = GetTargetLanguage();
        if (!ValidateTargetLanguage(target))
        {
            return;
        }

        if (!_rows.Any(row => !string.IsNullOrWhiteSpace(row.TargetText)))
        {
            MessageBox.Show(this, "保存できる翻訳結果がありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ConfirmIncompleteTranslations())
        {
            return;
        }

        var extension = _document.Extension;
        using var dialog = new SaveFileDialog
        {
            Title = "翻訳した言語ファイルを保存",
            Filter = extension == "json"
                ? "JSON ファイル (*.json)|*.json|すべてのファイル (*.*)|*.*"
                : "LANG ファイル (*.lang)|*.lang|すべてのファイル (*.*)|*.*",
            FileName = $"{target}.{extension}",
            DefaultExt = extension,
            OverwritePrompt = true
        };

        if (!string.IsNullOrWhiteSpace(_jarPath))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(_jarPath) ?? string.Empty;
        }

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var content = _document.Serialize(BuildOutputValues());
            await File.WriteAllTextAsync(dialog.FileName, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            _hasUnsavedTranslations = false;
            MessageBox.Show(this, "翻訳した言語ファイルを保存しました。\n\n" + dialog.FileName, "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "保存に失敗しました。\n\n" + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void applyButton_Click(object? sender, EventArgs e)
    {
        if (_document is null || _currentFile is null || _jarPath is null || _rows.Count == 0)
        {
            return;
        }

        var target = GetTargetLanguage();
        if (!ValidateTargetLanguage(target))
        {
            return;
        }

        if (!_rows.Any(row => !string.IsNullOrWhiteSpace(row.TargetText)))
        {
            MessageBox.Show(this, "適用できる翻訳結果がありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ConfirmIncompleteTranslations())
        {
            return;
        }

        var targetEntryName = $"assets/{_currentFile.Namespace}/lang/{target}.{_document.Extension}";
        var outputName = $"{Path.GetFileNameWithoutExtension(_jarPath)}.{target}.jar";
        var sourceDirectory = Path.GetDirectoryName(_jarPath) ?? string.Empty;
        var outputDirectory = Path.Combine(sourceDirectory, "translated");
        try
        {
            Directory.CreateDirectory(outputDirectory);
        }
        catch
        {
            outputDirectory = sourceDirectory;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "翻訳済み JAR の保存先",
            Filter = "JAR ファイル (*.jar)|*.jar|すべてのファイル (*.*)|*.*",
            FileName = outputName,
            DefaultExt = "jar",
            OverwritePrompt = true,
            InitialDirectory = outputDirectory
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(_jarPath), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(
                this,
                "元の JAR と同じファイルには保存できません。\n別のファイル名を指定してください。",
                "確認",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetBusy(true);
            statusLabel.Text = "翻訳済み JAR を書き出しています...";
            var content = _document.Serialize(BuildOutputValues());
            var sourceJar = _jarPath;
            var outputJar = dialog.FileName;

            await Task.Run(() => LanguageFileService.WriteTranslatedJar(sourceJar, targetEntryName, content, outputJar));

            _hasUnsavedTranslations = false;
            UpdateStats();

            var answer = MessageBox.Show(
                this,
                "翻訳済み JAR を保存しました。\n\n" +
                $"ファイル: {outputJar}\n" +
                $"追加/置換した言語ファイル: {targetEntryName}\n\n" +
                "注意: 元の JAR と同じ Mod の JAR を 2 つ置くと、Mod の二重読み込みでエラーになります。\n" +
                "使用するときは Minecraft を終了し、元の JAR をバックアップしてから置き換えてください。\n\n" +
                "保存先フォルダーを開きますか？",
                "保存完了",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (answer == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{outputJar}\"")
                {
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "JAR の保存に失敗しました。\n\n" + ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
            UpdateStats();
        }
    }

    private Dictionary<string, string> BuildOutputValues()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in _rows)
        {
            values[row.Key] = row.Include ? row.OutputText : row.SourceText;
        }

        return values;
    }

    private bool ConfirmIncompleteTranslations()
    {
        var failed = _rows.Count(row => row.Include && TranslationStatuses.IsFailed(row.Status));
        var warnings = _rows.Count(row => row.Include &&
            row.Status.StartsWith(TranslationStatuses.WarningPrefix, StringComparison.Ordinal));
        var untranslated = _rows.Count(row => row.Include &&
            string.IsNullOrWhiteSpace(row.TargetText) && !TranslationStatuses.IsFailed(row.Status));

        if (failed == 0 && warnings == 0 && untranslated == 0)
        {
            return true;
        }

        var answer = MessageBox.Show(
            this,
            $"未完了の項目があります。\n失敗: {failed} 件 / 要確認: {warnings} 件 / 未翻訳: {untranslated} 件\n\n" +
            "翻訳がない項目は原文のまま書き出されます。続行しますか？",
            "確認",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        return answer == DialogResult.Yes;
    }

    private bool ConfirmDiscardTranslations()
    {
        if (!_hasUnsavedTranslations)
        {
            return true;
        }

        var answer = MessageBox.Show(
            this,
            "翻訳結果がまだ保存されていません。破棄してよろしいですか？",
            "確認",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        return answer == DialogResult.Yes;
    }

    private void SaveSettings()
    {
        SaveProviderInputs();
        _settings.TargetLanguage = GetTargetLanguage();
        _settings.Provider = _activeProvider?.ToString() ?? _settings.Provider;
        _settings.RetranslateAll = retranslateAllCheck.Checked;
        _settings.ExtraSettings = new Dictionary<string, string>(_extraSettings, StringComparer.OrdinalIgnoreCase);
        AppSettings.Save(_settings);
    }

    private void serviceCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressProviderChange)
        {
            return;
        }

        var next = GetSelectedProvider()?.Kind;
        if (next is null || next == _activeProvider)
        {
            return;
        }

        SaveProviderInputs();
        _activeProvider = next;
        LoadProviderInputs();
        UpdateProviderUi();
        UpdateStats();
    }

    private void showKeyCheck_CheckedChanged(object? sender, EventArgs e)
    {
        apiKeyBox.UseSystemPasswordChar = !showKeyCheck.Checked;
    }

    private void grid_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        if (grid.IsCurrentCellDirty && colInclude is not null && grid.CurrentCell?.OwningColumn == colInclude)
        {
            grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }
    }

    private void grid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (_suppressGridEvents || e.RowIndex < 0 || colInclude is null)
        {
            return;
        }

        if (e.ColumnIndex == colInclude.Index)
        {
            UpdateStats();
        }
    }

    private void grid_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (_suppressGridEvents || colTarget is null || e.RowIndex < 0 || e.RowIndex >= _rows.Count)
        {
            return;
        }

        if (e.ColumnIndex != colTarget.Index)
        {
            return;
        }

        var row = _rows[e.RowIndex];
        if (string.IsNullOrWhiteSpace(row.TargetText))
        {
            row.Status = TranslationStatuses.Pending;
        }
        else
        {
            row.Status = TranslationStatuses.Edited;
            _hasUnsavedTranslations = true;
        }

        UpdateStats();
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (colStatus is null || e.CellStyle is null ||
            e.RowIndex < 0 || e.RowIndex >= _rows.Count || e.ColumnIndex != colStatus.Index)
        {
            return;
        }

        var status = _rows[e.RowIndex].Status;
        if (TranslationStatuses.IsFailed(status))
        {
            e.CellStyle.ForeColor = Color.Firebrick;
        }
        else if (status.StartsWith(TranslationStatuses.WarningPrefix, StringComparison.Ordinal))
        {
            e.CellStyle.ForeColor = Color.DarkOrange;
        }
        else if (status == TranslationStatuses.Translating)
        {
            e.CellStyle.ForeColor = Color.DimGray;
        }
        else if (TranslationStatuses.IsSuccessful(status))
        {
            e.CellStyle.ForeColor = Color.ForestGreen;
        }
        else if (status == TranslationStatuses.Canceled)
        {
            e.CellStyle.ForeColor = Color.SlateGray;
        }
        else
        {
            e.CellStyle.ForeColor = SystemColors.ControlText;
        }
    }

    private void grid_DataError(object? sender, DataGridViewDataErrorEventArgs e)
    {
        e.ThrowException = false;
    }

    private void Form1_DragEnter(object? sender, DragEventArgs e)
    {
        if (_busy)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true &&
            e.Data.GetData(DataFormats.FileDrop) is string[] files &&
            files.Any(file => file.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)))
        {
            e.Effect = DragDropEffects.Copy;
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private async void Form1_DragDrop(object? sender, DragEventArgs e)
    {
        if (_busy || !ConfirmDiscardTranslations())
        {
            return;
        }

        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
        {
            var jar = files.FirstOrDefault(file => file.EndsWith(".jar", StringComparison.OrdinalIgnoreCase));
            if (jar is not null)
            {
                await LoadJarAsync(jar);
            }
        }
    }

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_busy)
        {
            _translationCts?.Cancel();
            e.Cancel = true;
            statusLabel.Text = "翻訳を中止しています。完了後に再度閉じてください。";
            return;
        }

        if (!ConfirmDiscardTranslations())
        {
            e.Cancel = true;
            return;
        }

        SaveSettings();
        _translationCts?.Dispose();
        _translationCts = null;
        _httpClient.Dispose();
    }
}
