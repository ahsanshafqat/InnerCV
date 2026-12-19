namespace InnerCV.Application.Common.Exceptions;

public abstract class AppException(string message, int statusCode, string title) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public sealed class NotFoundException(string message) : AppException(message, 404, "Resource Not Found");
public sealed class ForbiddenException(string message) : AppException(message, 403, "Forbidden");
public sealed class ConflictException(string message) : AppException(message, 409, "Conflict");
public sealed class UnauthorizedAppException(string message) : AppException(message, 401, "Unauthorized");

public sealed class ValidationAppException : AppException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationAppException(string message, IDictionary<string, string[]>? errors = null)
        : base(message, 400, "Validation Failed")
    {
        Errors = errors is not null
            ? new Dictionary<string, string[]>(errors)
            : new Dictionary<string, string[]>();
    }
}
