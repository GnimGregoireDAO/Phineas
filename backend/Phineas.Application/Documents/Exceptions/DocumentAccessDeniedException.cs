namespace Phineas.Application.Documents.Exceptions;

public sealed class DocumentAccessDeniedException() : Exception("The current roles do not allow access to this document.");