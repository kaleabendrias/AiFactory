using System.Threading.Channels;

namespace AiFactory.Modules.Orchestration.Pipeline;

public interface IBuildJobQueue
{
    ValueTask EnqueueAsync(BuildJobRequest job, CancellationToken ct);
    ChannelReader<BuildJobRequest> Reader { get; }
}

public sealed class InMemoryBuildJobQueue : IBuildJobQueue
{
    private readonly Channel<BuildJobRequest> _channel =
        Channel.CreateUnbounded<BuildJobRequest>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ChannelReader<BuildJobRequest> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(BuildJobRequest job, CancellationToken ct)
        => _channel.Writer.WriteAsync(job, ct);
}
