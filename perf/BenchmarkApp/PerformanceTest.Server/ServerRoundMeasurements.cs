using System.Buffers.Binary;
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

    private readonly byte[] windows = new byte[8 + 62 * 10];
    private int windowCount;
    private double windowStart, windowCpu, windowMemory, windowMaxCpu, windowMaxMemory;

    internal bool Begin(string id, int round)
    {
        lock (gate)
        {
            if (run is null || id != run || round != nextRound || started != 0) return false;
            previousCpu = process.TotalProcessorTime;
            started = previousTime = Stopwatch.GetTimestamp();
            BinaryPrimitives.WriteInt64LittleEndian(windows, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            windowCount = 0;
            windowStart = windowCpu = windowMemory = windowMaxCpu = windowMaxMemory = 0;
            samples = 0;
            maxCpu = cpuSeconds = maxMemory = memorySeconds = 0;
            return true;
        }
    }

    internal (double ElapsedSeconds, int Samples, double MaxCpu, double AvgCpu, double MaxMemory, double AvgMemory, string? Windows) End(string id, int round)
    {
        lock (gate)
        {
            if (run is null || id != run || round != nextRound || started == 0) return default;
            Sample();
            var elapsed = Stopwatch.GetElapsedTime(started, previousTime).TotalSeconds;
            FlushWindow(elapsed);
            started = 0;
            nextRound++;
            return elapsed > 0
                ? (elapsed, samples, maxCpu, cpuSeconds / elapsed, maxMemory, memorySeconds / elapsed, Convert.ToBase64String(windows, 0, 8 + windowCount * 10))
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
        windowCpu += normalized;
        windowMemory += memory * elapsed;
        windowMaxCpu = Math.Max(windowMaxCpu, normalized / elapsed);
        windowMaxMemory = Math.Max(windowMaxMemory, memory);
        var roundElapsed = Stopwatch.GetElapsedTime(started, now).TotalSeconds;
        if (roundElapsed - windowStart >= 10) FlushWindow(roundElapsed);
    }

    private void FlushWindow(double end)
    {
        // Offsets are centiseconds. Values are CPU tenths of a percent and memory MiB.
        static ushort Quantize(double value) => (ushort)Math.Clamp(Math.Round(value), 0, ushort.MaxValue);
        var duration = end - windowStart;
        if (duration < 0.01 || windowCount >= 62) return;
        var destination = windows.AsSpan(8 + windowCount * 10);
        BinaryPrimitives.WriteUInt16LittleEndian(destination, Quantize(end * 100));
        BinaryPrimitives.WriteUInt16LittleEndian(destination[2..], Quantize(windowMaxCpu * 10));
        BinaryPrimitives.WriteUInt16LittleEndian(destination[4..], Quantize(windowCpu / duration * 10));
        BinaryPrimitives.WriteUInt16LittleEndian(destination[6..], Quantize(windowMaxMemory));
        BinaryPrimitives.WriteUInt16LittleEndian(destination[8..], Quantize(windowMemory / duration));
        windowCount++;
        windowStart = end;
        windowCpu = windowMemory = windowMaxCpu = windowMaxMemory = 0;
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
