using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MusicDistribution.Application.DTOs.Auth;

namespace MusicDistribution.Application.Services;

public class AuthService : IAuthService
{
    private readonly IConfiguration _configuration;

    public AuthService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<LoginResponse?> LoginAsync(
        LoginRequest request)
    {
        // Demo credentials for the assignment.
        if (request.Email != "admin@example.com" ||
            request.Password != "Password123!")
        {
            return Task.FromResult<LoginResponse?>(null);
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(
            _configuration.GetValue<int>("Jwt:ExpiresMinutes"));

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                "1"),

            new Claim(
                ClaimTypes.Email,
                request.Email),

            new Claim(
                ClaimTypes.Role,
                "Admin")
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString =
            new JwtSecurityTokenHandler()
                .WriteToken(token);

        return Task.FromResult<LoginResponse?>(
            new LoginResponse
            {
                Token = tokenString,
                ExpiresAt = expiresAt
            });
    }
}
