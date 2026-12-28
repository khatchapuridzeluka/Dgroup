namespace BuildMore.Application.Exceptions;

public class SpeechToTextException(string message, Exception? innerException = null) : Exception(message, innerException);
