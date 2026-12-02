using MagicOnion;
using MessagePack;

namespace PerformanceTest.Shared;

public interface IPerfTestService : IService<IPerfTestService>
{
    // Unary
    UnaryResult<Nil> UnaryParameterless();
    UnaryResult<string> UnaryArgRefReturnRef(string arg1, int arg2, int arg3);
    UnaryResult<string> UnaryArgDynamicArgumentTupleReturnRef(string arg1, int arg2, int arg3, int arg4);
    UnaryResult<int> UnaryArgDynamicArgumentTupleReturnValue(string arg1, int arg2, int arg3, int arg4);
    UnaryResult<(int StatusCode, byte[] Data)> UnaryLargePayloadAsync(string arg1, int arg2, int arg3, int arg4, byte[] arg5);
    UnaryResult<ComplexResponse> UnaryComplexAsync(string arg1, int arg2, int arg3, int arg4);

    // ServerStreaming
    Task<ServerStreamingResult<SimpleResponse>> ServerStreamingAsync(TimeSpan timeout);
    // Broadcast
    UnaryResult<BroadcastPositionMessage> BroadcastAsync(TimeSpan timeout, int targetFps);

    /// <summary>Runs a broadcast and returns its final server-side counters.</summary>
    /// <param name="timeout">Length of the broadcast.</param>
    /// <param name="targetFps">Target messages per second.</param>
    /// <returns>The broadcast count and the estimated number of sends to clients.</returns>
    UnaryResult<(long Messages, long EstimatedSends)> BroadcastWithMetricsAsync(TimeSpan timeout, int targetFps);
}
