using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Web.Application.Queries;

public class GetKyThiListQuery : ListQuery, IQuery<PagedResult<KyThiDto>>
{
    public int? ChungChiId { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
}

public record KyThiDto(int Id, string MaKyThi, string TenKyThi, DateOnly NgayThi, string? DiaDiem, string TenChungChi, int SoThiSinh);

public record GetKyThiByIdQuery(int Id) : IQuery<SaveKyThiCommand?>;

public record LookupDto(int Id, string Text);

public record GetChungChiLookupQuery : IQuery<List<LookupDto>>;

public class GetKyThiListHandler(AppDbContext db) : IQueryHandler<GetKyThiListQuery, PagedResult<KyThiDto>>
{
    public Task<PagedResult<KyThiDto>> Handle(GetKyThiListQuery query)
    {
        var source = db.KyThis.AsNoTracking();

        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.MaKyThi.Contains(search) || x.TenKyThi.Contains(search) || x.DiaDiem!.Contains(search));
        if (query.ChungChiId is { } chungChiId)
            source = source.Where(x => x.ChungChiId == chungChiId);
        if (query.TuNgay is { } tuNgay)
            source = source.Where(x => x.NgayThi >= tuNgay);
        if (query.DenNgay is { } denNgay)
            source = source.Where(x => x.NgayThi <= denNgay);

        return source.OrderByDescending(x => x.NgayThi).ThenByDescending(x => x.Id)
            .Select(x => new KyThiDto(x.Id, x.MaKyThi, x.TenKyThi, x.NgayThi, x.DiaDiem, x.ChungChi.TenChungChi, x.KetQuaThis.Count))
            .ToPagedAsync(query);
    }
}

public class GetKyThiByIdHandler(AppDbContext db) : IQueryHandler<GetKyThiByIdQuery, SaveKyThiCommand?>
{
    public Task<SaveKyThiCommand?> Handle(GetKyThiByIdQuery query) =>
        db.KyThis.AsNoTracking().Where(x => x.Id == query.Id)
            .Select(x => new SaveKyThiCommand
            {
                Id = x.Id,
                MaKyThi = x.MaKyThi,
                TenKyThi = x.TenKyThi,
                NgayThi = x.NgayThi,
                DiaDiem = x.DiaDiem,
                ChungChiId = x.ChungChiId
            })
            .FirstOrDefaultAsync();
}

public class GetChungChiLookupHandler(AppDbContext db) : IQueryHandler<GetChungChiLookupQuery, List<LookupDto>>
{
    public Task<List<LookupDto>> Handle(GetChungChiLookupQuery query) =>
        db.ChungChis.OrderBy(x => x.MaChungChi)
            .Select(x => new LookupDto(x.Id, x.MaChungChi + " - " + x.TenChungChi))
            .ToListAsync();
}
