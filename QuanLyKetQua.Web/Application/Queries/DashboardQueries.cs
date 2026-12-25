using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Queries;

public record GetDashboardQuery : IQuery<DashboardDto>;

public record DashboardDto(int ThiSinh, int ChungChi, int KyThi, int KetQua, int Dat, List<KetQuaThiDto> MoiNhat)
{
    public int TyLeDat => KetQua == 0 ? 0 : (int)Math.Round(Dat * 100.0 / KetQua);
}

public class GetDashboardHandler(AppDbContext db) : IQueryHandler<GetDashboardQuery, DashboardDto>
{
    public async Task<DashboardDto> Handle(GetDashboardQuery query) => new(
        await db.ThiSinhs.CountAsync(),
        await db.ChungChis.CountAsync(),
        await db.KyThis.CountAsync(),
        await db.KetQuaThis.CountAsync(),
        await db.KetQuaThis.CountAsync(x => x.XepLoai == KetQuaThi.Dat),
        await db.KetQuaThis.AsNoTracking().OrderByDescending(x => x.Id).Take(5).ToDto().ToListAsync());
}
