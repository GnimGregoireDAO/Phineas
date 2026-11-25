namespace Phineas.Application.Documents.Exceptions;

public sealed class DocumentTooLargeException() : Exception("The document exceeds the maximum allowed size.");