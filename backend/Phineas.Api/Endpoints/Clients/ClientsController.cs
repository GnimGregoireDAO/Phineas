using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Clients.Contracts;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Models;

namespace Phineas.Api.Endpoints.Clients;

/// <summary>Exposes the client profile endpoints for Directors and Sales Advisors.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
[Route("api/v1/clients")]
[Produces("application/json")]
[Tags("Clients")]
public sealed class ClientsController : ControllerBase
{
    private readonly IClientService clientService;

    /// <summary>Creates the clients controller.</summary>
    public ClientsController(IClientService clientService)
    {
        this.clientService = clientService;
    }

    /// <summary>Searches and lists client summaries.</summary>
    [HttpGet]
    [EndpointName("SearchClients")]
    [ProducesResponseType(typeof(PagedResult<ClientSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ClientSummaryResponse>>> Search(
        [FromQuery] ClientSearchQuery query,
        CancellationToken cancellationToken)
    {
        var criteria = new ClientSearchCriteria(query.Search, new PageRequest(query.Page, query.PageSize));

        return Ok(await clientService.SearchAsync(criteria, cancellationToken));
    }

    /// <summary>Gets a client profile by identifier.</summary>
    [HttpGet("{clientId:guid}")]
    [EndpointName("GetClient")]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientResponse>> GetClient(
        Guid clientId,
        CancellationToken cancellationToken) =>
        Ok(await clientService.GetAsync(clientId, cancellationToken));

    /// <summary>Creates a client profile.</summary>
    [HttpPost]
    [EndpointName("CreateClient")]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> Create(
        ClientInputRequest request,
        CancellationToken cancellationToken)
    {
        var created = await clientService.CreateAsync(ToApplication(request), cancellationToken);

        return CreatedAtAction(nameof(GetClient), new { clientId = created.Id }, created);
    }

    /// <summary>Updates a client profile.</summary>
    [HttpPut("{clientId:guid}")]
    [EndpointName("UpdateClient")]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> Update(
        Guid clientId,
        ClientInputRequest request,
        CancellationToken cancellationToken) =>
        Ok(await clientService.UpdateAsync(clientId, ToApplication(request), cancellationToken));

    private static SaveClientRequest ToApplication(ClientInputRequest request) =>
        new(
            request.Name ?? string.Empty,
            request.Email ?? string.Empty,
            request.Phone,
            request.Address);
}