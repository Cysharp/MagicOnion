using JetBrains.Profiler.Api;
using MagicOnion;
using MagicOnion.Server;
using PerformanceTest.Shared;
using PerformanceTest.Shared.Reporting;

namespace PerformanceTest.Server;

public class PerfTestControlService : ServiceBase<IPerfTestControlService>, IPerfTestControlService
{
    /// <inheritdoc />
    public UnaryResult<bool> BeginServerMeasurementAsync(string run, int round)
    {
        var measurements = Context.ServiceProvider.GetRequiredService<ServerRoundMeasurements>();
        return UnaryResult.FromResult(measurements.Begin(run, round));
    }

    /// <inheritdoc />
    public UnaryResult<(double ElapsedSeconds, int Samples, double MaxCpu, double AvgCpu, double MaxMemory, double AvgMemory, string? Windows)> EndServerMeasurementAsync(string run, int round)
    {
        var measurements = Context.ServiceProvider.GetRequiredService<ServerRoundMeasurements>();
        return UnaryResult.FromResult(measurements.End(run, round));
    }

    public UnaryResult<ServerInformation> GetServerInformationAsync()
    {
        return UnaryResult.FromResult(new ServerInformation(
            Environment.MachineName,
            ApplicationInformation.Current.BenchmarkerVersion,
            ApplicationInformation.Current.IsLatestMagicOnion,
            ApplicationInformation.Current.MagicOnionVersion,
            ApplicationInformation.Current.GrpcNetVersion,
            ApplicationInformation.Current.MessagePackVersion,
            ApplicationInformation.Current.MemoryPackVersion,
            ApplicationInformation.Current.IsReleaseBuild,
            ApplicationInformation.Current.FrameworkDescription,
            ApplicationInformation.Current.OSDescription,
            ApplicationInformation.Current.OSArchitecture,
            ApplicationInformation.Current.ProcessArchitecture,
            ApplicationInformation.Current.CpuModelName,
            ApplicationInformation.Current.IsServerGC,
            ApplicationInformation.Current.ProcessorCount,
            ApplicationInformation.Current.IsAttached));
    }

    public UnaryResult<(string serverMagicOnionVersion, bool enableLatestTag)> ExchangeMagicOnionVersionTagAsync(string? clientMagicOnionVersion, bool isLatestMagicOnionVersion)
    {
        var versionTag = $"{clientMagicOnionVersion}x{ApplicationInformation.Current.TagMagicOnionVersion}";
        // Both Server and Client is latest
        var isLatestTagEnabled = ApplicationInformation.Current.IsLatestMagicOnion && isLatestMagicOnionVersion;

        // keep in server
        DatadogMetricsRecorder.MagicOnionVersions = versionTag;
        DatadogMetricsRecorder.EnableLatestTag = isLatestTagEnabled;
        return UnaryResult.FromResult((versionTag, isLatestTagEnabled));
    }

    public UnaryResult<string> ExchangeScenarioAsync(string scenario)
    {
        // keep in server
        DatadogMetricsRecorder.Scenario = scenario;
        return UnaryResult.FromResult(scenario);
    }

    public UnaryResult SetMemoryProfilerCollectAllocationsAsync(bool enable)
    {
        MemoryProfiler.CollectAllocations(enable);
        return UnaryResult.CompletedResult;
    }

    public UnaryResult CreateMemoryProfilerSnapshotAsync(string name)
    {
        MemoryProfiler.GetSnapshot(name);
        return UnaryResult.CompletedResult;
    }
}
