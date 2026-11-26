namespace Phineas.Application.Transactions.Exceptions;

public sealed class TransactionNotFoundException() : Exception("The requested transaction does not exist.");

public sealed class TransactionReferenceNotFoundException(string reference)
    : Exception($"The referenced {reference} does not exist.");

public sealed class VehicleAlreadyInTransactionException()
    : Exception("The vehicle already has a pending transaction.");

public sealed class VehicleNotSellableException()
    : Exception("The vehicle must be Available or Reserved to be sold.");

public sealed class PaymentNotAllowedException()
    : Exception("Only an unpaid pending direct sale can be paid.");

public sealed class PaymentProviderUnavailableException(Exception? innerException = null)
    : Exception("The payment provider is unavailable.", innerException);

public sealed class InvalidPaymentWebhookException(Exception? innerException = null)
    : Exception("The payment webhook could not be verified.", innerException);