using Microsoft.AspNetCore.Mvc;
using PMS.Application.Organogram;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
// TODO: Add [Authorize] when auth middleware is fully wired
public class OrganogramController : ControllerBase
{
    private readonly GetOrganogramQueryHandler _handler;

    public OrganogramController(GetOrganogramQueryHandler handler)
    {
        _handler = handler;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganogramNodeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrganogramNodeDto>>> Get(CancellationToken ct)
    {
        // TODO: When auth is wired, scope by role:
        // - Employee role: pass ForEmployeeId = current user's employee ID
        // - Manager+: pass null (full org)
        var query = new GetOrganogramQuery(null, null);
        var result = await _handler.Handle(query, ct);
        return Ok(result);
    }
}
