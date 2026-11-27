using CodexUsageTaskbar.Services;
using CodexUsageTaskbar.Models;

if (args.Contains("--self-test"))
{
    var client = new RecoveryClient();
    using var service = new QuotaRefreshService(client);
    await service.RefreshNowAsync();
    await service.RefreshNowAsync();
    if (service.Current is null || service.Current.IsStale) throw new Exception("首次失败后未恢复");
    await service.RefreshNowAsync();
    if (service.Current is not { IsStale: true }) throw new Exception("未保留缓存");
    Console.WriteLine("PASS: first failure recovery and cached data");
    var slow = new SlowClient();
    using var bounded = new QuotaRefreshService(slow, TimeSpan.FromMilliseconds(100));
    var first = bounded.RefreshNowAsync();
    await bounded.RefreshNowAsync();
    if (slow.Calls != 1) throw new Exception("刷新重叠");
    await first.WaitAsync(TimeSpan.FromSeconds(2));
    await bounded.RefreshNowAsync().WaitAsync(TimeSpan.FromSeconds(2));
    if (slow.Calls != 2) throw new Exception("超时后未恢复");
    Console.WriteLine("PASS: timeout recovery and overlapping requests");
    return;
}

using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
if (args.Contains("--watch"))
{
    using var monitor = new QuotaRefreshService(new CodexAppServerClient());
    var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    int updates = 0;
    monitor.SnapshotUpdated += (_, current) =>
    {
        Console.WriteLine($"Periodic refresh: {current.UpdatedAt:O}, stale={current.IsStale}, 5H={current.FiveHour?.RemainingPercent}%, Weekly={current.Weekly?.RemainingPercent}%");
        if (!current.IsStale && ++updates >= 2) completed.TrySetResult();
    };
    monitor.Start();
    await completed.Task.WaitAsync(TimeSpan.FromSeconds(75));
    return;
}
var snapshot = await new CodexAppServerClient().RefreshAsync(cancellation.Token);
Console.WriteLine($"Live quota OK: 5H={snapshot.FiveHour?.RemainingPercent}%, Weekly={snapshot.Weekly?.RemainingPercent}%");

sealed class RecoveryClient : ICodeUsageClient
{
    private int calls;
    // 模拟启动时失败、恢复成功以及后续网络失败。
    public Task<QuotaSnapshot> RefreshAsync(CancellationToken cancellationToken)
    {
        if (++calls != 2) throw new IOException("模拟网络异常");
        return Task.FromResult(new QuotaSnapshot(new QuotaWindow(20, DateTimeOffset.UtcNow), null, DateTimeOffset.UtcNow, false));
    }
}

sealed class SlowClient : ICodeUsageClient
{
    public int Calls;
    // 模拟不响应的读取，验证超时能释放刷新锁。
    public Task<QuotaSnapshot> RefreshAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith<QuotaSnapshot>(
            _ => throw new OperationCanceledException(cancellationToken), TaskScheduler.Default);
    }
}
