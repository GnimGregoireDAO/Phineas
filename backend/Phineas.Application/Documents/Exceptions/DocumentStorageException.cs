namespace Phineas.Application.Documents.Exceptions;

public sealed class DocumentStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);