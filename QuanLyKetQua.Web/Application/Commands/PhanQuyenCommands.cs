using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Commands;

public class SaveRoleCommand : ICommand<Result>
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên role."), StringLength(50, ErrorMessage = "Tên role tối đa 50 ký tự.")]
    public string? Name { get; set; }

    public List<string> Permissions { get; set; } = [];
}

public record DeleteRoleCommand(string Id) : ICommand<Result>;

public class SaveUserCommand : ICommand<Result>
{
    public string? Id { get; set; }

    /// <summary>Người đang thao tác, do controller gán.</summary>
    public string? CurrentUserId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string? Email { get; set; }

    /// <summary>Bắt buộc khi thêm mới; khi sửa, để trống nghĩa là giữ nguyên.</summary>
    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];
}

public record DeleteUserCommand(string Id, string CurrentUserId) : ICommand<Result>;

internal static class IdentityResultExtensions
{
    public static string Message(this IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Code switch
    {
        "DuplicateRoleName" => "Tên role đã tồn tại.",
        "DuplicateUserName" or "DuplicateEmail" => "Email đã được sử dụng.",
        "PasswordTooShort" => "Mật khẩu tối thiểu 6 ký tự.",
        "PasswordRequiresDigit" => "Mật khẩu phải có chữ số.",
        "PasswordRequiresUpper" => "Mật khẩu phải có chữ hoa.",
        "PasswordRequiresLower" => "Mật khẩu phải có chữ thường.",
        "PasswordRequiresNonAlphanumeric" => "Mật khẩu phải có ký tự đặc biệt.",
        _ => e.Description
    }).Distinct());
}

public class SaveRoleHandler(RoleManager<IdentityRole> roles) : ICommandHandler<SaveRoleCommand, Result>
{
    public async Task<Result> Handle(SaveRoleCommand command)
    {
        command.Name = Validation.Clean(command.Name);
        var errors = Validation.Check(command);
        if (errors.Count > 0) return Result.Invalid(errors);

        IdentityRole? role;
        if (string.IsNullOrEmpty(command.Id))
        {
            role = new IdentityRole(command.Name!);
            var created = await roles.CreateAsync(role);
            if (!created.Succeeded) return Result.Invalid(nameof(command.Name), created.Message());
        }
        else
        {
            role = await roles.FindByIdAsync(command.Id);
            if (role is null) return Result.Fail("Không tìm thấy role.");
            if (role.Name == Permissions.AdminRole)
                return Result.Fail("Role Admin luôn có toàn quyền, không được sửa.");

            role.Name = command.Name;
            var updated = await roles.UpdateAsync(role);
            if (!updated.Succeeded) return Result.Invalid(nameof(command.Name), updated.Message());
        }

        var current = (await roles.GetClaimsAsync(role)).Where(c => c.Type == Permissions.ClaimType).ToList();
        var selected = Permissions.All.Intersect(command.Permissions).ToList();

        foreach (var claim in current.Where(c => !selected.Contains(c.Value)))
            await roles.RemoveClaimAsync(role, claim);
        foreach (var permission in selected.Except(current.Select(c => c.Value)))
            await roles.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));

        return Result.Success($"Đã lưu role {role.Name}.");
    }
}

public class DeleteRoleHandler(RoleManager<IdentityRole> roles, UserManager<IdentityUser> users)
    : ICommandHandler<DeleteRoleCommand, Result>
{
    public async Task<Result> Handle(DeleteRoleCommand command)
    {
        var role = await roles.FindByIdAsync(command.Id);
        if (role is null) return Result.Fail("Không tìm thấy role.");
        if (role.Name == Permissions.AdminRole) return Result.Fail("Không được xóa role Admin.");
        if ((await users.GetUsersInRoleAsync(role.Name!)).Count > 0)
            return Result.Fail("Không thể xóa: role đang được gán cho người dùng.");

        var result = await roles.DeleteAsync(role);
        return result.Succeeded ? Result.Success($"Đã xóa role {role.Name}.") : Result.Fail(result.Message());
    }
}

public class SaveUserHandler(UserManager<IdentityUser> users, RoleManager<IdentityRole> roles)
    : ICommandHandler<SaveUserCommand, Result>
{
    public async Task<Result> Handle(SaveUserCommand command)
    {
        command.Email = Validation.Clean(command.Email);
        var errors = Validation.Check(command);
        var isNew = string.IsNullOrEmpty(command.Id);
        if (isNew && string.IsNullOrEmpty(command.Password))
            errors[nameof(command.Password)] = "Vui lòng nhập mật khẩu.";
        if (errors.Count > 0) return Result.Invalid(errors);

        var selected = (await roles.Roles.Select(r => r.Name!).ToListAsync()).Intersect(command.Roles).ToList();

        var user = isNew ? new IdentityUser { EmailConfirmed = true } : await users.FindByIdAsync(command.Id!);
        if (user is null) return Result.Fail("Không tìm thấy người dùng.");

        if (!isNew && !selected.Contains(Permissions.AdminRole) && await users.IsInRoleAsync(user, Permissions.AdminRole)
            && (user.Id == command.CurrentUserId || user.Email == Permissions.AdminEmail))
            return Result.Invalid(nameof(command.Roles), "Không được gỡ role Admin của chính bạn hoặc tài khoản quản trị gốc.");
        if (!isNew && user.Email == Permissions.AdminEmail && command.Email != Permissions.AdminEmail)
            return Result.Invalid(nameof(command.Email), "Không được đổi email của tài khoản quản trị gốc.");

        // Kiểm tra mật khẩu trước khi ghi bất cứ thứ gì
        if (!string.IsNullOrEmpty(command.Password))
            foreach (var validator in users.PasswordValidators)
            {
                var check = await validator.ValidateAsync(users, user, command.Password);
                if (!check.Succeeded) return Result.Invalid(nameof(command.Password), check.Message());
            }

        user.Email = user.UserName = command.Email;
        var saved = isNew ? await users.CreateAsync(user, command.Password!) : await users.UpdateAsync(user);
        if (!saved.Succeeded) return Result.Invalid(nameof(command.Email), saved.Message());

        if (!isNew && !string.IsNullOrEmpty(command.Password))
        {
            await users.RemovePasswordAsync(user);
            var changed = await users.AddPasswordAsync(user, command.Password);
            if (!changed.Succeeded) return Result.Invalid(nameof(command.Password), changed.Message());
        }

        var currentRoles = await users.GetRolesAsync(user);
        await users.RemoveFromRolesAsync(user, currentRoles.Except(selected));
        await users.AddToRolesAsync(user, selected.Except(currentRoles));

        return Result.Success($"Đã lưu người dùng {user.Email}.");
    }
}

public class DeleteUserHandler(UserManager<IdentityUser> users) : ICommandHandler<DeleteUserCommand, Result>
{
    public async Task<Result> Handle(DeleteUserCommand command)
    {
        var user = await users.FindByIdAsync(command.Id);
        if (user is null) return Result.Fail("Không tìm thấy người dùng.");
        if (user.Id == command.CurrentUserId || user.Email == Permissions.AdminEmail)
            return Result.Fail("Không được xóa chính bạn hoặc tài khoản quản trị gốc.");

        var result = await users.DeleteAsync(user);
        return result.Succeeded ? Result.Success($"Đã xóa người dùng {user.Email}.") : Result.Fail(result.Message());
    }
}
