using Phineas.Application.Documents.Exceptions;

namespace Phineas.Application.Documents.DTOs;

public enum DocumentParentKind
{
    Client,
    Vehicle,
    Transaction
}

public sealed record DocumentParent(DocumentParentKind Kind, Guid Id)
{
    public static DocumentParent From(Guid? clientId, Guid? vehicleId, Guid? transactionId)
    {
        var supplied = new (DocumentParentKind Kind, Guid? Id)[]
            {
                (DocumentParentKind.Client, clientId),
                (DocumentParentKind.Vehicle, vehicleId),
                (DocumentParentKind.Transaction, transactionId)
            }
            .Where(parent => parent.Id.HasValue)
            .ToArray();

        if (supplied.Length != 1)
        {
            throw new DocumentParentRequiredException();
        }

        return new DocumentParent(supplied[0].Kind, supplied[0].Id!.Value);
    }
}