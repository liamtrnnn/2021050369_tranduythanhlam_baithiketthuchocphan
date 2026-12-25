using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Tests;

public class ChungChiKyThiTests : IDisposable
{
    private readonly TestDb _db = new();

    private async Task<KetQuaThi> SeedKetQua()
    {
        var chungChi = new ChungChi { MaChungChi = "CC0001", TenChungChi = "B1", NgonNgu = "Anh", Bac = "B1", DiemDat = 4 };
        var ketQua = new KetQuaThi
        {
            MaKetQua = "KQ0001",
            ThiSinh = new ThiSinh { MaThiSinh = "TS0001", HoTen = "A", CCCD = "000000000001", GioiTinh = "Nam" },
            KyThi = new KyThi { MaKyThi = "KT0001", TenKyThi = "Đợt 1", ChungChi = chungChi },
            Nghe = 5, Noi = 5, Doc = 5, Viet = 5
        };
        ketQua.TinhDiem(chungChi.DiemDat);
        _db.Context.Add(ketQua);
        await _db.Context.SaveChangesAsync();
        return ketQua;
    }

    [Fact]
    public async Task Changing_pass_mark_reclassifies_results()
    {
        var ketQua = await SeedKetQua();

        var result = await new SaveChungChiHandler(_db.Context).Handle(new SaveChungChiCommand
        {
            Id = ketQua.KyThi.ChungChiId, TenChungChi = "B2", NgonNgu = "Anh", Bac = "B2", DiemDat = 6
        });

        Assert.True(result.Ok);
        Assert.Equal(KetQuaThi.KhongDat, ketQua.XepLoai);
    }

    [Fact]
    public async Task Linked_data_cannot_be_deleted()
    {
        var ketQua = await SeedKetQua();

        Assert.False((await new DeleteThiSinhHandler(_db.Context).Handle(new(ketQua.ThiSinhId))).Ok);
        Assert.False((await new DeleteKyThiHandler(_db.Context).Handle(new(ketQua.KyThiId))).Ok);
        Assert.False((await new DeleteChungChiHandler(_db.Context).Handle(new(ketQua.KyThi.ChungChiId))).Ok);
    }

    [Fact]
    public async Task KyThi_requires_existing_ChungChi()
    {
        var result = await new SaveKyThiHandler(_db.Context).Handle(new SaveKyThiCommand
        {
            TenKyThi = "Đợt 1", NgayThi = new DateOnly(2026, 1, 1), ChungChiId = 99
        });

        Assert.Contains("ChungChiId", result.Errors!.Keys);
    }

    public void Dispose() => _db.Dispose();
}
