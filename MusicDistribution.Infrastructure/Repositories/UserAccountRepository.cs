using Microsoft.EntityFrameworkCore;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Infrastructure.Persistence;

namespace MusicDistribution.Infrastructure.Repositories;

public class UserAccountRepository : IUserAccountRepository
{
    private readonly AppDbContext _context;

    public UserAccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserAccount?> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        // Emails are stored lowercase by UserAccount, so lowering the input
        // here keeps the lookup off SQLite's case-sensitive comparison.
        var normalised = email.Trim().ToLowerInvariant();

        return await _context.UserAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalised);
    }
}
