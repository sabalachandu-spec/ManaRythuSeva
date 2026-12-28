using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Repositories;

public sealed class UserRepository(ApplicationDbContext dbContext) : IUserRepository
{
    public Task<AppUser?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        dbContext.AppUsers.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<AppUser?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.AppUsers.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task AddAsync(AppUser user, CancellationToken cancellationToken)
    {
        dbContext.AppUsers.Add(user);
        if (user.Role == AppRoles.Farmer)
        {
            dbContext.FarmerProfiles.Add(new FarmerProfile { UserId = user.Id });
        }
        else if (user.Role == AppRoles.Buyer)
        {
            dbContext.BuyerProfiles.Add(new BuyerProfile { UserId = user.Id });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
