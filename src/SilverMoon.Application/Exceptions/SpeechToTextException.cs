namespace SilverMoon.Application.Exceptions;

public class SpeechToTextException(string message, Exception? innerException = null) : Exception(message, innerException);
