using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Data;

namespace QuanLyKetQua.Web.Application.Queries;

public class GetThiSinhListQuery : ListQuery, IQuery<PagedResult<ThiSinhDto>>
{
    public string? GioiTinh { get; set; }
    public string? Lop { get; set; }
}

public record ThiSinhDto(int Id, string MaThiSinh, string HoTen, DateOnly NgaySinh, string GioiTinh, string CCCD,
    string? Email, string? SoDienThoai, string? Lop, int SoKetQua);

public record GetThiSinhByIdQuery(int Id) : IQuery<SaveThiSinhCommand?>;

public record GetThiSinhDetailQuery(int Id) : IQuery<ThiSinhDetailDto?>;

public record ThiSinhDetailDto(ThiSinhDto ThiSinh, List<KetQuaThiDto> KetQuas);

public record GetLopListQuery : IQuery<List<string>>;

public record GetThiSinhTemplateQuery : IQuery<byte[]>;

public class GetThiSinhListHandler(AppDbContext db) : IQueryHandler<GetThiSinhListQuery, PagedResult<ThiSinhDto>>
{
    public Task<PagedResult<ThiSinhDto>> Handle(GetThiSinhListQuery query)
    {
        var source = db.ThiSinhs.AsNoTracking();

        if (Validation.Clean(query.Search) is { } search)
            source = source.Where(x => x.MaThiSinh.Contains(search) || x.HoTen.Contains(search) || x.CCCD.Contains(search));
        if (!string.IsNullOrEmpty(query.GioiTinh))
            source = source.Where(x => x.GioiTinh == query.GioiTinh);
        if (!string.IsNullOrEmpty(query.Lop))
            source = source.Where(x => x.Lop == query.Lop);

        return source.OrderByDescending(x => x.Id)
            .Select(x => new ThiSinhDto(x.Id, x.MaThiSinh, x.HoTen, x.NgaySinh, x.GioiTinh, x.CCCD, x.Email, x.SoDienThoai, x.Lop, x.KetQuaThis.Count))
            .ToPagedAsync(query);
    }
}

public class GetThiSinhByIdHandler(AppDbContext db) : IQueryHandler<GetThiSinhByIdQuery, SaveThiSinhCommand?>
{
    public Task<SaveThiSinhCommand?> Handle(GetThiSinhByIdQuery query) =>
        db.ThiSinhs.AsNoTracking().Where(x => x.Id == query.Id)
            .Select(x => new SaveThiSinhCommand
            {
                Id = x.Id,
                MaThiSinh = x.MaThiSinh,
                HoTen = x.HoTen,
                NgaySinh = x.NgaySinh,
                GioiTinh = x.GioiTinh,
                CCCD = x.CCCD,
                Email = x.Email,
                SoDienThoai = x.SoDienThoai,
                Lop = x.Lop
            })
            .FirstOrDefaultAsync();
}

public class GetThiSinhDetailHandler(AppDbContext db) : IQueryHandler<GetThiSinhDetailQuery, ThiSinhDetailDto?>
{
    public async Task<ThiSinhDetailDto?> Handle(GetThiSinhDetailQuery query)
    {
        var thiSinh = await db.ThiSinhs.AsNoTracking().Where(x => x.Id == query.Id)
            .Select(x => new ThiSinhDto(x.Id, x.MaThiSinh, x.HoTen, x.NgaySinh, x.GioiTinh, x.CCCD, x.Email, x.SoDienThoai, x.Lop, x.KetQuaThis.Count))
            .FirstOrDefaultAsync();
        if (thiSinh is null) return null;

        var ketQuas = await db.KetQuaThis.AsNoTracking()
            .Where(x => x.ThiSinhId == query.Id)
            .OrderByDescending(x => x.KyThi.NgayThi)
            .ToDto()
            .ToListAsync();

        return new ThiSinhDetailDto(thiSinh, ketQuas);
    }
}

public class GetLopListHandler(AppDbContext db) : IQueryHandler<GetLopListQuery, List<string>>
{
    public Task<List<string>> Handle(GetLopListQuery query) =>
        db.ThiSinhs.Where(x => x.Lop != null).Select(x => x.Lop!).Distinct().OrderBy(x => x).ToListAsync();
}

public class GetThiSinhTemplateHandler : IQueryHandler<GetThiSinhTemplateQuery, byte[]>
{
    public Task<byte[]> Handle(GetThiSinhTemplateQuery query) => Task.FromResult(ExcelHelper.CreateTemplate(
        ImportThiSinhCommand.Headers,
        ["Phạm Minh Dũng", "20/08/2004", "Nam", "001204000099", "dung@example.com", "0912345678", "CNTT02"]));
}
