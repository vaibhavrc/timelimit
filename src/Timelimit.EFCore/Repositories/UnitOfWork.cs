using Timelimit.Domain.Repositories;
using Timelimit.EFCore.Context;

namespace Timelimit.EFCore.Repositories;

public class UnitOfWork(ApplicationDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);
}
