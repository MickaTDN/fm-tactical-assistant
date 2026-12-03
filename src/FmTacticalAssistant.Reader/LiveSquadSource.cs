using System.Diagnostics;
using FmTacticalAssistant.Core;

namespace FmTacticalAssistant.Reader;

public sealed class LiveSquadSource : ISquadSource
{
    private static readonly TimeSpan ScanTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(30);
    private Lease? current;

    // Live integration requires a recorded review of the applicable Steam and publisher terms.
    // The distributed build has no runtime option to bypass this policy.
    private static bool TermsPermitExternalReading => false;

    public CaptureResult Capture(CancellationToken cancellationToken)
    {
        current = null;
        cancellationToken.ThrowIfCancellationRequested();
        if (!TermsPermitExternalReading)
            return new(ConnectionState.TermsPending);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ScanTimeout);
        var (state, memory) = WindowsMemory.Connect();
        using (memory)
        {
            if (memory is null)
                return new(state);
            try
            {
                var (result, anchor) = new SquadReader(memory).Capture(timeout.Token);
                if (anchor is not null)
                    current = new(memory.Identity, anchor, Stopwatch.GetTimestamp());
                return result;
            }
            catch (MemoryReadException error)
            {
                return new(error.State);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new(ConnectionState.IncompleteRead);
            }
        }
    }

    public ConnectionState CheckCurrent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (current is not { } lease)
            return ConnectionState.SessionChanged;
        if (Stopwatch.GetElapsedTime(lease.StartedAt) >= LeaseDuration)
            return Invalidate(ConnectionState.Expired);

        var (state, memory) = WindowsMemory.Connect();
        using (memory)
        {
            if (memory is null)
                return Invalidate(state);
            try
            {
                if (memory.Identity != lease.Process || !new SquadReader(memory).IsCurrent(lease.Anchor, cancellationToken))
                    return Invalidate(ConnectionState.SessionChanged);
            }
            catch (MemoryReadException error)
            {
                return Invalidate(error.State);
            }
        }
        return ConnectionState.Ready;
    }

    private ConnectionState Invalidate(ConnectionState state)
    {
        current = null;
        return state;
    }

    private sealed record Lease(ProcessIdentity Process, SquadAnchor Anchor, long StartedAt);
}
