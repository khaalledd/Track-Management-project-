namespace MusicDistribution.Domain.Exceptions;

/// <summary>
/// A deliberate business-rule refusal, thrown by the domain with a message
/// written to be read by the caller.
/// <para>
/// This exists so the API can tell "the track is already with this DSP" apart
/// from an <see cref="InvalidOperationException"/> that EF or LINQ threw for
/// its own reasons. Without the distinction, every internal failure would be
/// reported as a 409 with the framework's own message - which is how
/// connection strings and SQL end up in a response body.
/// </para>
/// It derives from <see cref="InvalidOperationException"/> so existing callers
/// that catch that type keep working.
/// </summary>
public class DomainException : InvalidOperationException
{
    public DomainException(string message)
        : base(message)
    {
    }
}
