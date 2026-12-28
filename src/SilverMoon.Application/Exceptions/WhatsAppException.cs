namespace SilverMoon.Application.Exceptions;

public class WhatsAppException(string message, Exception? innerException = null) : Exception(message, innerException);
