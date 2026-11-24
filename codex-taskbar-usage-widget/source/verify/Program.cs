using CodexUsageTaskbar.Services;

using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var snapshot = await new CodexAppServerClient().RefreshAsync(cancellation.Token);
Console.WriteLine($"Live quota OK: 5H={snapshot.FiveHour?.RemainingPercent}%, Weekly={snapshot.Weekly?.RemainingPercent}%");
