namespace Phineas.Application.Documents.Exceptions;

public sealed class DocumentParentNotFoundException() : Exception("The referenced client, vehicle or transaction does not exist.");