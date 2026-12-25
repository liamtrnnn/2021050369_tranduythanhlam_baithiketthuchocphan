using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Queries;

/// <summary>Kết quả thi kèm dữ liệu liên kết: thí sinh, kỳ thi, chứng chỉ.</summary>
public record KetQuaThiDto(int Id, string MaKetQua, string MaThiSinh, string HoTen, string MaKyThi, string TenKyThi,
    DateOnly NgayThi, string TenChungChi, string Bac, decimal Nghe, decimal Noi, decimal Doc, decimal Viet,
    decimal DiemTrungBinh, string XepLoai, string? GhiChu);

public static class KetQuaThiProjection
{
    public static IQueryable<KetQuaThiDto> ToDto(this IQueryable<KetQuaThi> source) => source.Select(x => new KetQuaThiDto(
        x.Id, x.MaKetQua, x.ThiSinh.MaThiSinh, x.ThiSinh.HoTen, x.KyThi.MaKyThi, x.KyThi.TenKyThi, x.KyThi.NgayThi,
        x.KyThi.ChungChi.TenChungChi, x.KyThi.ChungChi.Bac, x.Nghe, x.Noi, x.Doc, x.Viet, x.DiemTrungBinh, x.XepLoai, x.GhiChu));
}
