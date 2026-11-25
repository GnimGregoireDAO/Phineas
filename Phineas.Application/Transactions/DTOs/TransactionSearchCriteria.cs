using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Transactions.DTOs;

public sealed record TransactionSearchCriteria(
    TransactionStatus? Status,
    Guid? ClientId,
    Guid? VehicleId,
    PageRequest Page);