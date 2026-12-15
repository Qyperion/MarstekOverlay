namespace MarstekOverlay.Desktop.Services;

public enum ReleaseLookupFailure
{
    /// <summary>No answer: no connection, or none in time.</summary>
    Unreachable,

    /// <summary>An answer with a status of failure, such as the limit of requests an hour.</summary>
    Refused,

    /// <summary>An answer without a release version in it.</summary>
    Unreadable,
}
