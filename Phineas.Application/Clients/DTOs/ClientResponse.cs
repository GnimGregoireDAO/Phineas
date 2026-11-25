namespace Phineas.Application.Clients.DTOs;

public sealed record ClientResponse(Guid Id, string Name, string Email, string? Phone, string? Address);