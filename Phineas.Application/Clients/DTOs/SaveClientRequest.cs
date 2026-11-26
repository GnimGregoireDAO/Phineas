namespace Phineas.Application.Clients.DTOs;

public sealed record SaveClientRequest(string Name, string Email, string? Phone, string? Address);