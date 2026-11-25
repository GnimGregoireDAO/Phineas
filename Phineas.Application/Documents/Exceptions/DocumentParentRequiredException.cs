namespace Phineas.Application.Documents.Exceptions;

public sealed class DocumentParentRequiredException() : Exception("A client, vehicle or transaction must be supplied.");