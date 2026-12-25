using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Web.Application.Queries;

public class GetKetQuaThiListQuery : ListQuery, IQuery<PagedResult<KetQuaThiDto>>
{
    public int? KyThiId { get; set; }
    public int? ChungChiId { get; set; }
    public string? XepLoai { get; set; }
}

public record GetKetQuaThiByIdQuery(int Id) : IQuery<SaveKetQuaThiCommand?>;

public record GetKetQuaThiLookupQuery : IQuery<KetQuaThiLookups>;

public record KetQuaThiLookups(List<LookupDto> ThiSinhs, List<LookupDto> KyThis);

public record GetKetQuaThiTemplateQuery : IQuery<byte[]>;

public class GetKetQuaThiListHandler(AppDbContext db) : IQueryHandler<GetKetQuaThiListQuery, PagedResult<KetQuaThiDto>>
{
    public Task<PagedResult<KetQuaThiDto>> Handle(GetKetQuaThiListQuery query)
    {
        var source = db.KetQuaThis.AsNoTracking();

        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.MaKetQua.Contains(search) || x.ThiSinh.MaThiSinh.Contains(search)
                                       || x.ThiSinh.HoTen.Contains(search) || x.ThiSinh.CCCD.Contains(search));
        if (query.KyThiId is { } kyThiId)
            source = source.Where(x => x.KyThiId == kyThiId);
        if (query.ChungChiId is { } chungChiId)
            source = source.Where(x => x.KyThi.ChungChiId == chungChiId);
        if (!string.IsNullOrEmpty(query.XepLoai))
            source = source.Where(x => x.XepLoai == query.XepLoai);

        return source.OrderByDescending(x => x.Id).ToDto().ToPagedAsync(query);
    }
}

public class GetKetQuaThiByIdHandler(AppDbContext db) : IQueryHandler<GetKetQuaThiByIdQuery, SaveKetQuaThiCommand?>
{
    public Task<SaveKetQuaThiCommand?> Handle(GetKetQuaThiByIdQuery query) =>
        db.KetQuaThis.AsNoTracking().Where(x => x.Id == query.Id)
            .Select(x => new SaveKetQuaThiCommand
            {
                Id = x.Id,
                MaKetQua = x.MaKetQua,
                ThiSinhId = x.ThiSinhId,
                KyThiId = x.KyThiId,
                Nghe = x.Nghe,
                Noi = x.Noi,
                Doc = x.Doc,
                Viet = x.Viet,
                GhiChu = x.GhiChu
            })
            .FirstOrDefaultAsync();
}

public class GetKetQuaThiLookupHandler(AppDbContext db) : IQueryHandler<GetKetQuaThiLookupQuery, KetQuaThiLookups>
{
    public async Task<KetQuaThiLookups> Handle(GetKetQuaThiLookupQuery query) => new(
        await db.ThiSinhs.OrderBy(x => x.MaThiSinh)
            .Select(x => new LookupDto(x.Id, x.MaThiSinh + " - " + x.HoTen)).ToListAsync(),
        await db.KyThis.OrderByDescending(x => x.NgayThi)
            .Select(x => new LookupDto(x.Id, x.MaKyThi + " - " + x.TenKyThi)).ToListAsync());
}

public class GetKetQuaThiTemplateHandler : IQueryHandler<GetKetQuaThiTemplateQuery, byte[]>
{
    public Task<byte[]> Handle(GetKetQuaThiTemplateQuery query) => Task.FromResult(ExcelHelper.CreateTemplate(
        ImportKetQuaThiCommand.Headers,
        ["TS0001", "KT0002", "7", "6.5", "6", "5.5", "Dòng mẫu"]));
}
