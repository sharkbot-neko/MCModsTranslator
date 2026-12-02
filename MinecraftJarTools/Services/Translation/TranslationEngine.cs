namespace MinecraftJarTools.Services.Translation;

public enum TranslationOutcome
{
    Success,
    Warning,
    Failed
}

public sealed record TranslationItemResult(int Index, string Text, TranslationOutcome Outcome, string? Detail);

public sealed record TranslationRunResult(Exception? FatalError, bool Canceled);

/// <summary>
/// プレースホルダーの退避・復元と、サービスのバッチ処理・同時実行制御を担当します。
/// </summary>
public sealed class TranslationEngine
{
    public async Task<TranslationRunResult> TranslateAsync(
        ITranslationService service,
        IReadOnlyList<string> texts,
        string sourceLanguage,
        string targetLanguage,
        IProgress<TranslationItemResult>? progress,
        CancellationToken cancellationToken)
    {
        var pending = new List<PendingItem>();
        for (var index = 0; index < texts.Count; index++)
        {
            var protectedText = PlaceholderProtector.Protect(texts[index]);
            if (!protectedText.HasTranslatableContent)
            {
                Report(progress, new TranslationItemResult(index, protectedText.Original, TranslationOutcome.Success, "変更なし"));
            }
            else
            {
                pending.Add(new PendingItem(index, protectedText));
            }
        }

        if (pending.Count == 0)
        {
            return new TranslationRunResult(null, cancellationToken.IsCancellationRequested);
        }

        var batchSize = Math.Max(1, service.MaxBatchSize);
        var batches = new List<List<PendingItem>>();
        for (var offset = 0; offset < pending.Count; offset += batchSize)
        {
            batches.Add(pending.GetRange(offset, Math.Min(batchSize, pending.Count - offset)));
        }

        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var semaphore = new SemaphoreSlim(Math.Max(1, service.MaxConcurrency));
        Exception? fatalError = null;
        var fatalLock = new object();
        var tasks = new List<Task>(batches.Count);

        foreach (var batch in batches)
        {
            tasks.Add(ProcessBatchAsync(batch));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return new TranslationRunResult(fatalError, cancellationToken.IsCancellationRequested);

        async Task ProcessBatchAsync(List<PendingItem> batch)
        {
            var acquired = false;
            try
            {
                try
                {
                    await semaphore.WaitAsync(linkedCancellation.Token).ConfigureAwait(false);
                    acquired = true;
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                var maskedTexts = batch.Select(item => item.Protected.Text).ToList();
                var results = await service.TranslateBatchAsync(
                    maskedTexts,
                    sourceLanguage,
                    targetLanguage,
                    linkedCancellation.Token).ConfigureAwait(false);

                if (results.Count != batch.Count)
                {
                    throw new TranslationException("翻訳サービスの応答数がリクエストと一致しませんでした。", isFatal: false);
                }

                for (var index = 0; index < batch.Count; index++)
                {
                    var item = batch[index];
                    if (string.IsNullOrWhiteSpace(results[index]))
                    {
                        Report(progress, new TranslationItemResult(
                            item.Index,
                            string.Empty,
                            TranslationOutcome.Failed,
                            "翻訳サービスから空の結果が返されました。"));
                        continue;
                    }

                    var restored = item.Protected.Restore(results[index]);
                    Report(progress, new TranslationItemResult(
                        item.Index,
                        restored.Text,
                        restored.IsWarning ? TranslationOutcome.Warning : TranslationOutcome.Success,
                        restored.Detail));
                }
            }
            catch (OperationCanceledException) when (linkedCancellation.IsCancellationRequested || cancellationToken.IsCancellationRequested)
            {
                // キャンセル時は未完了の行を呼び出し側で処理します。
            }
            catch (OperationCanceledException)
            {
                ReportFailure(batch, "リクエストがタイムアウトしました。");
            }
            catch (TranslationException ex) when (ex.IsFatal)
            {
                lock (fatalLock)
                {
                    fatalError ??= ex;
                }

                ReportFailure(batch, ex.Message);
                try
                {
                    linkedCancellation.Cancel();
                }
                catch
                {
                    // すでに破棄されている場合は無視します。
                }
            }
            catch (Exception ex)
            {
                ReportFailure(batch, ex.Message);
            }
            finally
            {
                if (acquired)
                {
                    semaphore.Release();
                }
            }
        }

        void ReportFailure(List<PendingItem> batch, string message)
        {
            var detail = string.IsNullOrWhiteSpace(message) ? "翻訳に失敗しました。" : message;
            foreach (var item in batch)
            {
                Report(progress, new TranslationItemResult(item.Index, string.Empty, TranslationOutcome.Failed, detail));
            }
        }
    }

    private static void Report(IProgress<TranslationItemResult>? progress, TranslationItemResult result)
    {
        if (progress is null)
        {
            return;
        }

        try
        {
            progress.Report(result);
        }
        catch
        {
            // UI が閉じられた場合など、進捗通知の失敗は無視します。
        }
    }

    private sealed record PendingItem(int Index, ProtectedText Protected);
}
