namespace GenusPulse.SharedKernel.Exceptions;

public class GenusPulseException(string message) : Exception(message);
public class NotFoundException(string entity, object key) : GenusPulseException($"{entity} with key '{key}' was not found.");
public class UnauthorizedException(string message = "Unauthorized access.") : GenusPulseException(message);
public class ValidationException(List<string> errors) : GenusPulseException("Validation failed.")
{
    public List<string> Errors { get; } = errors;
}
