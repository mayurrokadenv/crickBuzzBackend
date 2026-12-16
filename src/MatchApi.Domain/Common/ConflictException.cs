namespace MatchApi.Domain.Common;

// Thrown when a request clashes with data already saved (record already exists, or the score sent
// is older than the saved score). Endpoints return it as 409 Conflict.
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
