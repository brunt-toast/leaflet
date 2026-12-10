namespace LibClientTests.Fakes;

internal sealed class ManagedMemoryPeakTracker : IDisposable
{
    private readonly Timer _timer;
    private long _peak;

    public ManagedMemoryPeakTracker()
    {
        _timer = new Timer(_ => Sample(), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(10));
    }

    public long Peak
    {
        get
        {
            Sample();
            return Interlocked.Read(ref _peak);
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
    }

    private void Sample()
    {
        long current = GC.GetTotalMemory(forceFullCollection: false);
        long peak = Interlocked.Read(ref _peak);

        while (current > peak)
        {
            long original = Interlocked.CompareExchange(ref _peak, current, peak);

            if (original == peak)
            {
                return;
            }

            peak = original;
        }
    }
}
