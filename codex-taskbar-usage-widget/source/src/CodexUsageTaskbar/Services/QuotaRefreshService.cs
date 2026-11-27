using CodexUsageTaskbar.Models;

namespace CodexUsageTaskbar.Services;

public sealed class QuotaRefreshService(ICodeUsageClient client, TimeSpan? requestTimeout = null) : IDisposable
{
    private readonly PeriodicTimer timer = new(TimeSpan.FromSeconds(10));
    private readonly CancellationTokenSource cancellation = new();
    private readonly SemaphoreSlim refreshGate = new(1, 1);
    public QuotaSnapshot? Current { get; private set; }
    public event EventHandler<QuotaSnapshot>? SnapshotUpdated;

    // 启动持续刷新，单次读取失败不会结束整个循环。
    public void Start() => _ = RefreshLoopAsync();

    // 合并重复刷新请求，并为每次读取设置独立超时。
    public async Task RefreshNowAsync()
    {
        if (cancellation.IsCancellationRequested || !await refreshGate.WaitAsync(0)) return;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
            timeout.CancelAfter(requestTimeout ?? TimeSpan.FromSeconds(30));
            try
            {
                Current = await client.RefreshAsync(timeout.Token).WaitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { return; }
            catch (Exception)
            {
                if (Current is not null) Current = Current with { IsStale = true };
            }
            if (Current is not null) SnapshotUpdated?.Invoke(this, Current);
        }
        finally { refreshGate.Release(); }
    }

    // 定时重试，关闭组件导致的取消属于正常退出。
    private async Task RefreshLoopAsync()
    {
        try
        {
            await RefreshNowAsync();
            while (await timer.WaitForNextTickAsync(cancellation.Token)) await RefreshNowAsync();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
    }

    // 取消当前读取及后续定时刷新。
    public void Dispose() { cancellation.Cancel(); timer.Dispose(); }
}
