using MusicDistribution.Application.DTOs.Auth;

namespace MusicDistribution.Application.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request);
}
