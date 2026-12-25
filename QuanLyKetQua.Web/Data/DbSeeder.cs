using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        await db.Database.MigrateAsync();

        if (!await roles.RoleExistsAsync(Permissions.AdminRole))
            await roles.CreateAsync(new IdentityRole(Permissions.AdminRole));

        if (!await roles.RoleExistsAsync(Permissions.UserRole))
        {
            var role = new IdentityRole(Permissions.UserRole);
            await roles.CreateAsync(role);
            foreach (var permission in Permissions.All.Where(p => p.EndsWith(".Xem")))
                await roles.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));
        }

        await SeedUserAsync(users, Permissions.AdminEmail, "Admin@123", Permissions.AdminRole);
        await SeedUserAsync(users, "user@gmail.com", "User@123", Permissions.UserRole);
        await SeedSampleDataAsync(db);
    }

    private static async Task SeedUserAsync(UserManager<IdentityUser> users, string email, string password, string role)
    {
        if (await users.FindByEmailAsync(email) is not null) return;

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(user, role);
    }

    private static async Task SeedSampleDataAsync(AppDbContext db)
    {
        if (await db.ChungChis.AnyAsync() || await db.ThiSinhs.AnyAsync()) return;

        var b1 = new ChungChi { MaChungChi = "CC0001", TenChungChi = "Tiếng Anh bậc 3 (VSTEP B1)", NgonNgu = "Tiếng Anh", Bac = "B1", DiemDat = 4.0m };
        var b2 = new ChungChi { MaChungChi = "CC0002", TenChungChi = "Tiếng Anh bậc 4 (VSTEP B2)", NgonNgu = "Tiếng Anh", Bac = "B2", DiemDat = 6.0m };
        var c1 = new ChungChi { MaChungChi = "CC0003", TenChungChi = "Tiếng Anh bậc 5 (VSTEP C1)", NgonNgu = "Tiếng Anh", Bac = "C1", DiemDat = 8.5m };

        var kt1 = new KyThi { MaKyThi = "KT0001", TenKyThi = "Thi chuẩn đầu ra B1 - Đợt 1/2026", NgayThi = new DateOnly(2026, 3, 15), DiaDiem = "Phòng A101", ChungChi = b1 };
        var kt2 = new KyThi { MaKyThi = "KT0002", TenKyThi = "Thi chuẩn đầu ra B2 - Đợt 2/2026", NgayThi = new DateOnly(2026, 9, 20), DiaDiem = "Phòng B203", ChungChi = b2 };

        ThiSinh[] thiSinhs =
        [
            new() { MaThiSinh = "TS0001", HoTen = "Nguyễn Văn An", NgaySinh = new DateOnly(2004, 1, 12), GioiTinh = "Nam", CCCD = "001204000001", Email = "an@example.com", Lop = "CNTT01" },
            new() { MaThiSinh = "TS0002", HoTen = "Trần Thị Bình", NgaySinh = new DateOnly(2004, 5, 3), GioiTinh = "Nữ", CCCD = "001304000002", Lop = "CNTT01" },
            new() { MaThiSinh = "TS0003", HoTen = "Lê Hoàng Cường", NgaySinh = new DateOnly(2003, 11, 25), GioiTinh = "Nam", CCCD = "001203000003", Lop = "KT02" }
        ];

        (ThiSinh ThiSinh, KyThi KyThi, decimal[] Diem)[] scores =
        [
            (thiSinhs[0], kt1, [6.5m, 5.5m, 7m, 6m]),
            (thiSinhs[1], kt1, [3m, 4m, 3.5m, 3m]),
            (thiSinhs[2], kt2, [7m, 6.5m, 6m, 6.5m])
        ];

        db.AddRange(b1, b2, c1, kt1, kt2);
        db.AddRange(thiSinhs);
        for (var i = 0; i < scores.Length; i++)
        {
            var (thiSinh, kyThi, diem) = scores[i];
            var ketQua = new KetQuaThi { MaKetQua = $"KQ{i + 1:D4}", ThiSinh = thiSinh, KyThi = kyThi, Nghe = diem[0], Noi = diem[1], Doc = diem[2], Viet = diem[3] };
            ketQua.TinhDiem(kyThi.ChungChi.DiemDat);
            db.Add(ketQua);
        }
        await db.SaveChangesAsync();
    }
}
