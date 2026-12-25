using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Web.Application.Queries;

public class GetChungChiListQuery : ListQuery, IQuery<PagedResult<ChungChiDto>>
{
    public string? NgonNgu { get; set; }
}

public record ChungChiDto(int Id, string MaChungChi, string TenChungChi, string NgonNgu, string Bac, decimal DiemDat, int SoKyThi);

public record GetChungChiByIdQuery(int Id) : IQuery<SaveChungChiCommand?>;

public record GetNgonNguListQuery : IQuery<List<string>>;

public class GetChungChiListHandler(AppDbContext db) : IQueryHandler<GetChungChiListQuery, PagedResult<ChungChiDto>>
{
    public Task<PagedResult<ChungChiDto>> Handle(GetChungChiListQuery query)
    {
        var source = db.ChungChis.AsNoTracking();

        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.MaChungChi.Contains(search) || x.TenChungChi.Contains(search) || x.Bac.Contains(search));
        if (!string.IsNullOrEmpty(query.NgonNgu))
            source = source.Where(x => x.NgonNgu == query.NgonNgu);

        return source.OrderBy(x => x.Id)
            .Select(x => new ChungChiDto(x.Id, x.MaChungChi, x.TenChungChi, x.NgonNgu, x.Bac, x.DiemDat, x.KyThis.Count))
            .ToPagedAsync(query);
    }
}

public class GetChungChiByIdHandler(AppDbContext db) : IQueryHandler<GetChungChiByIdQuery, SaveChungChiCommand?>
{
    public Task<SaveChungChiCommand?> Handle(GetChungChiByIdQuery query) =>
        db.ChungChis.AsNoTracking().Where(x => x.Id == query.Id)
            .Select(x => new SaveChungChiCommand
            {
                Id = x.Id,
                MaChungChi = x.MaChungChi,
                TenChungChi = x.TenChungChi,
                NgonNgu = x.NgonNgu,
                Bac = x.Bac,
                DiemDat = x.DiemDat
            })
            .FirstOrDefaultAsync();
}

public class GetNgonNguListHandler(AppDbContext db) : IQueryHandler<GetNgonNguListQuery, List<string>>
{
    public Task<List<string>> Handle(GetNgonNguListQuery query) =>
        db.ChungChis.Select(x => x.NgonNgu).Distinct().OrderBy(x => x).ToListAsync();
}
