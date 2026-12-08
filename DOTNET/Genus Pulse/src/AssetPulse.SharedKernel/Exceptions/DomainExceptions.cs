namespace AssetPulse.SharedKernel.Exceptions;

public class AssetPulseException(string message) : Exception(message);
public class NotFoundException(string entity, object key) : AssetPulseException($"{entity} with key '{key}' was not found.");
public class UnauthorizedException(string message = "Unauthorized access.") : AssetPulseException(message);
public class ValidationException(List<string> errors) : AssetPulseException("Validation failed.")
{
    public List<string> Errors { get; } = errors;
}
