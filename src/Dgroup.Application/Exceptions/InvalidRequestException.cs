namespace Dgroup.Application.Exceptions;

public class InvalidRequestException(ErrorCode code, string message) : Exception(message)
{
    public ErrorCode Code { get; } = code;
}
