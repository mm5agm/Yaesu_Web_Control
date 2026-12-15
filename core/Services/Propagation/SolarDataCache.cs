namespace RadioWebControl.Core.Services.Propagation;

/// <summary>
/// Fetches <see cref="SolarReport"/> from hamqsl.com no more than once an hour,
/// however many browsers ask. N0NBH updates the feed every few hours and asks
/// users not to hammer it. A failed fetch keeps the last good report and waits
/// five minutes before trying again, so a dead network costs one request per
/// five minutes rather than one per page load.
/// </summary>
public sealed class SolarDataCache
{
    public static readonly Uri DefaultSource = new("https://www.hamqsl.com/solarxml.php");
    public static readonly TimeSpan Fresh = TimeSpan.FromHours(1);
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(5);

    private readonly Func<CancellationToken, Task<string>> _fetch;
    private readonly Func<DateTime> _utcNow;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SolarReport? _last;
    private DateTime _nextFetchUtc = DateTime.MinValue;

    public SolarDataCache(HttpClient http, Uri? source = null)
        : this(ct => http.GetStringAsync(source ?? DefaultSource, ct), () => DateTime.UtcNow) { }

    /// <summary>For tests: a fetch that needs no network, and a clock.</summary>
    public SolarDataCache(Func<CancellationToken, Task<string>> fetch, Func<DateTime> utcNow)
    {
        _fetch = fetch;
        _utcNow = utcNow;
    }

    /// <summary>The newest report, or null if none has ever been fetched.</summary>
    public async Task<SolarReport?> GetAsync(CancellationToken ct = default)
    {
        if (_utcNow() < _nextFetchUtc) return _last;
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var now = _utcNow();
            if (now < _nextFetchUtc) return _last;   // another caller just fetched
            try
            {
                var report = SolarXmlParser.Parse(await _fetch(ct).ConfigureAwait(false), now);
                if (report is not null)
                {
                    _last = report;
                    _nextFetchUtc = now + Fresh;
                    return _last;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
            }
            _nextFetchUtc = now + RetryAfterFailure;
            return _last;
        }
        finally
        {
            _gate.Release();
        }
    }
}
