using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;
using NerdLandia.Domain.Lists;
using NerdLandia.Infrastructure.Identity;
using Npgsql;

namespace NerdLandia.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IAppDbContext
{
    public DbSet<UserList> Lists => Set<UserList>();

    public DbSet<ListItem> ListItems => Set<ListItem>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // Last line of defence for races; the services check these rules before saving.
            throw pg.ConstraintName switch
            {
                ListItemConfiguration.UniqueCatalogIdIndex => new ConflictException("item_already_in_list", "Este item já está na lista."),
                UserListConfiguration.UniqueNameIndex => new ConflictException("list_name_taken", "Você já tem uma lista com esse nome."),
                UserListConfiguration.UniqueSteamLibraryIndex => new ConflictException("steam_import_in_progress", "Uma importação da Steam já está em andamento."),
                _ => new ConflictException("conflict", "O registro já existe."),
            };
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        if (Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
