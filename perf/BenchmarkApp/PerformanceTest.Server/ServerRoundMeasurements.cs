using System.Diagnostics;

namespace PerformanceTest.Server;

internal sealed class ServerRoundMeasurements : BackgroundService
{
    private readonly string? run = Environment.GetEnvironmentVariable("BENCHMARK_MEASUREMENT_ID");
    private readonly object gate = new();
    private readonly Process process = Process.GetCurrentProcess();
    private int nextRound;
    private long started;
    private long previousTime;
    private TimeSpan previousCpu;
    private int samples;
    private double maxCpu, cpuSeconds, maxMemory, memorySeconds;

    internal bool Begin(string id, int round)
    {
        lock (gate)
        {
            if (run is null || id != run || round != nextRound || started != 0) return false;
            previousCpu = process.TotalProcessorTime;
            started = previousTime = Stopwatch.GetTimestamp();
            samples = 0;
            maxCpu = cpuSeconds = maxMemory = memorySeconds = 0;
            return true;
        }
    }

    internal (double ElapsedSeconds, int Samples, double MaxCpu, double AvgCpu, double MaxMemory, double AvgMemory) End(string id, int round)
    {
        lock (gate)
        {
            if (run is null || id != run || round != nextRound || started == 0) return default;
            Sample();
            var elapsed = Stopwatch.GetElapsedTime(started, previousTime).TotalSeconds;
            started = 0;
            nextRound++;
            return elapsed > 0
                ? (elapsed, samples, maxCpu, cpuSeconds / elapsed, maxMemory, memorySeconds / elapsed)
                : default;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (run is null) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            lock (gate)
            {
                if (started != 0) Sample();
            }
        }
    }

    private void Sample()
    {
        var cpu = process.TotalProcessorTime;
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(previousTime, now).TotalSeconds;
        if (elapsed <= 0) return;
        var normalized = (cpu - previousCpu).TotalSeconds * 100 / Environment.ProcessorCount;
        var memory = Environment.WorkingSet / (1024d * 1024);
        maxCpu = Math.Max(maxCpu, normalized / elapsed);
        cpuSeconds += normalized;
        maxMemory = Math.Max(maxMemory, memory);
        memorySeconds += memory * elapsed;
        previousCpu = cpu;
        previousTime = now;
        samples++;
    }

    public override void Dispose()
    {
        base.Dispose();
        lock (gate)
        {
            started = 0;
            process.Dispose();
        }
    }
}
