using Microsoft.EntityFrameworkCore;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Application.Abstractions;

/// <summary>
/// Persistence port. Exposes EF Core sets directly (pragmatic choice, see ADR 0001):
/// queries stay expressive and testable against a real PostgreSQL.
/// </summary>
public interface IAppDbContext
{
    DbSet<UserList> Lists { get; }

    DbSet<ListItem> ListItems { get; }

    /// <summary>Saves changes; unique-key violations surface as <see cref="Common.ConflictException"/>.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}
