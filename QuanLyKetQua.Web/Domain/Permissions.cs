using System.Security.Claims;

namespace QuanLyKetQua.Web.Domain;

public static class Permissions
{
    public const string ClaimType = "Permission";
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
    public const string AdminEmail = "admin@gmail.com";

    public static readonly (string Key, string Name, string[] Actions)[] Modules =
    [
        ("ThiSinh", "Thí sinh", ["Xem", "Them", "Sua", "Xoa", "Import"]),
        ("ChungChi", "Chứng chỉ", ["Xem", "Them", "Sua", "Xoa"]),
        ("KyThi", "Kỳ thi", ["Xem", "Them", "Sua", "Xoa"]),
        ("KetQuaThi", "Kết quả thi", ["Xem", "Them", "Sua", "Xoa", "Import"])
    ];

    public static IEnumerable<string> All => Modules.SelectMany(m => m.Actions.Select(a => $"{m.Key}.{a}"));

    public static string ActionName(string action) => action switch
    {
        "Them" => "Thêm",
        "Sua" => "Sửa",
        "Xoa" => "Xóa",
        _ => action
    };

    public static bool Can(this ClaimsPrincipal user, string permission) =>
        user.IsInRole(AdminRole) || user.HasClaim(ClaimType, permission);
}
