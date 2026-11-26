namespace Phineas.Application.Documents.Exceptions;

public sealed class UnsupportedDocumentException() : Exception("The document is empty, not allowed, or does not match its declared type.");