using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Application.Interfaces;

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByEmailAsync(string email);
}
