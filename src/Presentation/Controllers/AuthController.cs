using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Presentation.Utils;

namespace Presentation.Controllers;

// Public token-minting endpoint. There is NO auth on this controller and the backend
// never validates the token it issues - APIM's validate-jwt policy does that.
[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;

    public AuthController(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("token")]
    public IActionResult CreateToken()
    {
        var result = _tokenService.GenerateToken();
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return Ok(result.Value);
    }
}
