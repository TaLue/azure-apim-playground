using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

// Issues signed JWTs for testing APIM's validate-jwt policy. The backend itself
// never validates these tokens - it only mints them.
public interface ITokenService
{
    Result<TokenResponse> GenerateToken();
}
