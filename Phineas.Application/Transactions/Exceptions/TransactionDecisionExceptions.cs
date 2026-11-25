namespace Phineas.Application.Transactions.Exceptions;

public sealed class TransactionNotPendingException()
    : Exception("Only a pending transaction can be approved or rejected.");

public sealed class TransactionPaymentRequiredException()
    : Exception("A direct sale must be paid before it is approved.");