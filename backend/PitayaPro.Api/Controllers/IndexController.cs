using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PitayaPro.Api.Contracts.Index;

namespace PitayaPro.Api.Controllers;

/// <summary>
/// The landing page after login. Authenticated users only - anonymous requests get 401.
/// </summary>
[ApiController]
[Route("api/index")]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
public class IndexController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IndexResponse>(StatusCodes.Status200OK)]
    public ActionResult<IndexResponse> Get()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue(JwtRegisteredClaimNames.Email);
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        if (string.IsNullOrEmpty(email) || !Guid.TryParse(userId, out var id))
        {
            return Unauthorized();
        }

        return Ok(new IndexResponse(id, email, roles));
    }
}
