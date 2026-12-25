using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser, IdentityRole, string>(options)
{
    public DbSet<ThiSinh> ThiSinhs => Set<ThiSinh>();
    public DbSet<ChungChi> ChungChis => Set<ChungChi>();
    public DbSet<KyThi> KyThis => Set<KyThi>();
    public DbSet<KetQuaThi> KetQuaThis => Set<KetQuaThi>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ThiSinh>(e =>
        {
            e.Property(x => x.MaThiSinh).HasMaxLength(10);
            e.Property(x => x.HoTen).HasMaxLength(100);
            e.Property(x => x.GioiTinh).HasMaxLength(10);
            e.Property(x => x.CCCD).HasMaxLength(12);
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.SoDienThoai).HasMaxLength(15);
            e.Property(x => x.Lop).HasMaxLength(30);
            e.HasIndex(x => x.MaThiSinh).IsUnique();
            e.HasIndex(x => x.CCCD).IsUnique();
        });

        builder.Entity<ChungChi>(e =>
        {
            e.Property(x => x.MaChungChi).HasMaxLength(10);
            e.Property(x => x.TenChungChi).HasMaxLength(150);
            e.Property(x => x.NgonNgu).HasMaxLength(50);
            e.Property(x => x.Bac).HasMaxLength(20);
            e.Property(x => x.DiemDat).HasPrecision(4, 2);
            e.HasIndex(x => x.MaChungChi).IsUnique();
        });

        builder.Entity<KyThi>(e =>
        {
            e.Property(x => x.MaKyThi).HasMaxLength(10);
            e.Property(x => x.TenKyThi).HasMaxLength(150);
            e.Property(x => x.DiaDiem).HasMaxLength(200);
            e.HasIndex(x => x.MaKyThi).IsUnique();
            e.HasOne(x => x.ChungChi).WithMany(x => x.KyThis).HasForeignKey(x => x.ChungChiId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<KetQuaThi>(e =>
        {
            e.Property(x => x.MaKetQua).HasMaxLength(10);
            foreach (var score in new[] { nameof(KetQuaThi.Nghe), nameof(KetQuaThi.Noi), nameof(KetQuaThi.Doc), nameof(KetQuaThi.Viet), nameof(KetQuaThi.DiemTrungBinh) })
                e.Property<decimal>(score).HasPrecision(4, 2);
            e.Property(x => x.XepLoai).HasMaxLength(20);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasIndex(x => x.MaKetQua).IsUnique();
            e.HasIndex(x => new { x.ThiSinhId, x.KyThiId }).IsUnique();
            e.HasOne(x => x.ThiSinh).WithMany(x => x.KetQuaThis).HasForeignKey(x => x.ThiSinhId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.KyThi).WithMany(x => x.KetQuaThis).HasForeignKey(x => x.KyThiId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
