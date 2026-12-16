using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NerdLandia.Application.Abstractions;
using NerdLandia.Application.Common;

namespace NerdLandia.Application.Users;

public interface IProfileService
{
    Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<UserDto> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);

    Task<UserStatsDto> GetStatsAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed class ProfileService(
    IUserAccountService accounts,
    IAppDbContext db,
    IValidator<UpdateProfileRequest> validator) : IProfileService
{
    public async Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        await accounts.FindAsync(userId, cancellationToken) ?? throw UserGone();

    public async Task<UserDto> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var avatar = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        return await accounts.UpdateProfileAsync(userId, request.DisplayName!.Trim(), avatar, cancellationToken) ?? throw UserGone();
    }

    public async Task<UserStatsDto> GetStatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var items = await (
                from item in db.ListItems.AsNoTracking()
                join list in db.Lists.AsNoTracking() on item.ListId equals list.Id
                where list.OwnerId == userId
                select item)
            .ToListAsync(cancellationToken);

        return StatsCalculator.Calculate(items);
    }

    private static UnauthorizedException UserGone() => new("Usuário não encontrado.");
}
