using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Queries;

public class GetRoleListQuery : ListQuery, IQuery<PagedResult<RoleDto>>;

public record RoleDto(string Id, string Name, int SoNguoiDung, int SoQuyen);

public record GetRoleByIdQuery(string Id) : IQuery<SaveRoleCommand?>;

public record GetRoleNamesQuery : IQuery<List<string>>;

public class GetUserListQuery : ListQuery, IQuery<PagedResult<UserDto>>
{
    public string? Role { get; set; }
}

public record UserDto(string Id, string Email, List<string> Roles);

public record GetUserByIdQuery(string Id) : IQuery<SaveUserCommand?>;

public class GetRoleListHandler(AppDbContext db) : IQueryHandler<GetRoleListQuery, PagedResult<RoleDto>>
{
    public Task<PagedResult<RoleDto>> Handle(GetRoleListQuery query)
    {
        var source = db.Roles.AsNoTracking();
        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.Name!.Contains(search));

        return source.OrderBy(x => x.Name)
            .Select(x => new RoleDto(x.Id, x.Name!,
                db.UserRoles.Count(u => u.RoleId == x.Id),
                db.RoleClaims.Count(c => c.RoleId == x.Id && c.ClaimType == Permissions.ClaimType)))
            .ToPagedAsync(query);
    }
}

public class GetRoleByIdHandler(AppDbContext db) : IQueryHandler<GetRoleByIdQuery, SaveRoleCommand?>
{
    public async Task<SaveRoleCommand?> Handle(GetRoleByIdQuery query)
    {
        var role = await db.Roles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == query.Id);
        if (role is null) return null;

        var permissions = await db.RoleClaims
            .Where(c => c.RoleId == role.Id && c.ClaimType == Permissions.ClaimType)
            .Select(c => c.ClaimValue!)
            .ToListAsync();

        return new SaveRoleCommand { Id = role.Id, Name = role.Name, Permissions = permissions };
    }
}

public class GetRoleNamesHandler(AppDbContext db) : IQueryHandler<GetRoleNamesQuery, List<string>>
{
    public Task<List<string>> Handle(GetRoleNamesQuery query) =>
        db.Roles.OrderBy(x => x.Name).Select(x => x.Name!).ToListAsync();
}

public class GetUserListHandler(AppDbContext db) : IQueryHandler<GetUserListQuery, PagedResult<UserDto>>
{
    public Task<PagedResult<UserDto>> Handle(GetUserListQuery query)
    {
        var source = db.Users.AsNoTracking();
        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.Email!.Contains(search));
        if (!string.IsNullOrEmpty(query.Role))
            source = source.Where(x => db.UserRoles.Any(ur => ur.UserId == x.Id
                && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == query.Role)));

        return source.OrderBy(x => x.Email)
            .Select(x => new UserDto(x.Id, x.Email!,
                db.Roles.Where(r => db.UserRoles.Any(ur => ur.UserId == x.Id && ur.RoleId == r.Id))
                    .Select(r => r.Name!).ToList()))
            .ToPagedAsync(query);
    }
}

public class GetUserByIdHandler(AppDbContext db) : IQueryHandler<GetUserByIdQuery, SaveUserCommand?>
{
    public async Task<SaveUserCommand?> Handle(GetUserByIdQuery query)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == query.Id);
        if (user is null) return null;

        var roles = await db.Roles
            .Where(r => db.UserRoles.Any(ur => ur.UserId == user.Id && ur.RoleId == r.Id))
            .Select(r => r.Name!)
            .ToListAsync();

        return new SaveUserCommand { Id = user.Id, Email = user.Email, Roles = roles };
    }
}
