using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using QuanLyKetQua.Web.Application.Abstractions;

namespace QuanLyKetQua.Web.Application.Commands;

public class LoginCommand : ICommand<Result>
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), DataType(DataType.Password)]
    public string? Password { get; set; }

    public bool RememberMe { get; set; }
}

public record LogoutCommand : ICommand<Result>;

public class LoginHandler(SignInManager<IdentityUser> signIn) : ICommandHandler<LoginCommand, Result>
{
    public async Task<Result> Handle(LoginCommand command)
    {
        var result = await signIn.PasswordSignInAsync(command.Email!.Trim(), command.Password!, command.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut) return Result.Fail("Tài khoản tạm khóa do đăng nhập sai nhiều lần.");
        return result.Succeeded ? Result.Success("Đăng nhập thành công.") : Result.Fail("Email hoặc mật khẩu không đúng.");
    }
}

public class LogoutHandler(SignInManager<IdentityUser> signIn) : ICommandHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand command)
    {
        await signIn.SignOutAsync();
        return Result.Success("Đã đăng xuất.");
    }
}
