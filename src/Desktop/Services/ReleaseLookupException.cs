using System.Globalization;

namespace MarstekOverlay.Desktop.Services;

/// <param name="statusCode">The HTTP status of an answer that refused.</param>
public sealed class ReleaseLookupException(ReleaseLookupFailure failure, int? statusCode = null, Exception? innerException = null)
    : Exception(
        statusCode is { } code
            ? string.Create(CultureInfo.InvariantCulture, $"The latest release could not be found out: {failure}, HTTP {code}.")
            : $"The latest release could not be found out: {failure}.",
        innerException)
{
    public ReleaseLookupFailure Failure { get; } = failure;

    public int? StatusCode { get; } = statusCode;
}
