using Phineas.Application.Common.Models;

namespace Phineas.Application.Clients.DTOs;

public sealed record ClientSearchCriteria(string? Search, PageRequest Page);