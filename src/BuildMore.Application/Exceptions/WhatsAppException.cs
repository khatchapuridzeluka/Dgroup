namespace BuildMore.Application.Exceptions;

public class WhatsAppException(string message, Exception? innerException = null) : Exception(message, innerException);
