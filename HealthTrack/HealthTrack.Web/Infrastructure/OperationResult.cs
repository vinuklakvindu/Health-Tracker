namespace HealthTrack.Web.Infrastructure;

/// <summary>Answer from a service: did it work, and what should the user be told?</summary>
public record OperationResult(bool Succeeded, string Message)
{
    public static OperationResult Success(string message) => new(true, message);
    public static OperationResult Failure(string message) => new(false, message);
}
