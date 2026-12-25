using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Tests;

public class PhanQuyenTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly ServiceProvider _services;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly UserManager<IdentityUser> _users;

    public PhanQuyenTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<AppDbContext>(_db.Context);
        services.AddIdentityCore<IdentityUser>(o => o.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        _services = services.BuildServiceProvider();
        _roles = _services.GetRequiredService<RoleManager<IdentityRole>>();
        _users = _services.GetRequiredService<UserManager<IdentityUser>>();
    }

    [Fact]
    public async Task Role_keeps_only_valid_selected_permissions()
    {
        var save = new SaveRoleHandler(_roles);
        await save.Handle(new() { Name = "GiaoVu", Permissions = ["ThiSinh.Xem", "ThiSinh.Them", "Fake.Xem"] });
        var id = (await _roles.FindByNameAsync("GiaoVu"))!.Id;

        await save.Handle(new() { Id = id, Name = "GiaoVu", Permissions = ["ThiSinh.Xem"] });
        var role = await new GetRoleByIdHandler(_db.Context).Handle(new(id));

        Assert.Equal(["ThiSinh.Xem"], role!.Permissions);
    }

    [Fact]
    public async Task Admin_cannot_remove_own_role_or_delete_self()
    {
        await _roles.CreateAsync(new IdentityRole("Admin"));
        var save = new SaveUserHandler(_users, _roles);
        Assert.True((await save.Handle(new() { Email = "a@test.com", Password = "Abc@123", Roles = ["Admin"] })).Ok);
        var me = (await _users.FindByEmailAsync("a@test.com"))!.Id;

        var demote = await save.Handle(new() { Id = me, CurrentUserId = me, Email = "a@test.com" });
        var delete = await new DeleteUserHandler(_users).Handle(new(me, me));

        Assert.Contains("Roles", demote.Errors!.Keys);
        Assert.False(delete.Ok);
    }

    public void Dispose()
    {
        _services.Dispose();
        _db.Dispose();
    }
}
