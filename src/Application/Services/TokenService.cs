using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Application.Services;

public class TokenService : ITokenService
{
    private const int TokenLifetimeSeconds = 3600;

    private readonly JwtOptions _jwtOptions;

    public TokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }

    public Result<TokenResponse> GenerateToken()
    {
        if (string.IsNullOrWhiteSpace(_jwtOptions.Secret))
        {
            return Result.Failure<TokenResponse>(Error.Failure("Jwt.Secret", "JWT secret is not configured."));
        }

        byte[] keyBytes;
        try
        {
            // The secret is stored base64-encoded (e.g. in Key Vault). Decode it to raw bytes
            // so the signing key matches how APIM's validate-jwt interprets a base64 key.
            keyBytes = Convert.FromBase64String(_jwtOptions.Secret);
        }
        catch (FormatException)
        {
            return Result.Failure<TokenResponse>(Error.Failure("Jwt.Secret", "JWT secret must be a valid base64 string."));
        }

        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddSeconds(TokenLifetimeSeconds);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "playground-user"),
            new Claim(JwtRegisteredClaimNames.Name, "Playground User"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        var response = new TokenResponse
        {
            Token = tokenString,
            ExpiresIn = TokenLifetimeSeconds
        };

        return Result.Success(response);
    }
}
