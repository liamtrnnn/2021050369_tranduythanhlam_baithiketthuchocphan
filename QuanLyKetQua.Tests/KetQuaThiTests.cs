using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Tests;

public class KetQuaThiTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly KyThi _kyThi = new()
    {
        MaKyThi = "KT0001", TenKyThi = "Đợt 1",
        ChungChi = new ChungChi { MaChungChi = "CC0001", TenChungChi = "B2", NgonNgu = "Anh", Bac = "B2", DiemDat = 6 }
    };
    private readonly ThiSinh _thiSinh = new() { MaThiSinh = "TS0001", HoTen = "Nguyễn A", CCCD = "000000000001", GioiTinh = "Nam" };

    public KetQuaThiTests()
    {
        _db.Context.AddRange(_kyThi, _thiSinh);
        _db.Context.SaveChanges();
    }

    private SaveKetQuaThiHandler Save => new(_db.Context);

    private SaveKetQuaThiCommand Command(decimal score) => new()
    {
        ThiSinhId = _thiSinh.Id, KyThiId = _kyThi.Id, Nghe = score, Noi = score, Doc = score, Viet = score
    };

    private async Task<KetQuaThiDto> Single(string? xepLoai = null) =>
        (await new GetKetQuaThiListHandler(_db.Context).Handle(new() { XepLoai = xepLoai })).Items.Single();

    [Theory]
    [InlineData(5.5, 6, 6, 5.5, 6.0, KetQuaThi.Dat)]     // TB 5,75 làm tròn lên 6,0
    [InlineData(5.5, 6, 6, 5, 5.5, KetQuaThi.KhongDat)]  // TB 5,625 làm tròn xuống 5,5
    public async Task Average_is_rounded_and_classified(double nghe, double noi, double doc, double viet, double average, string xepLoai)
    {
        var command = Command(0);
        (command.Nghe, command.Noi, command.Doc, command.Viet) = ((decimal)nghe, (decimal)noi, (decimal)doc, (decimal)viet);

        await Save.Handle(command);
        var item = await Single(xepLoai);

        Assert.Equal(((decimal)average, "KQ0001", "Nguyễn A", "B2"), (item.DiemTrungBinh, item.MaKetQua, item.HoTen, item.Bac));
    }

    [Fact]
    public async Task Rejects_duplicate_and_out_of_range_scores()
    {
        Assert.True((await Save.Handle(Command(7))).Ok);

        Assert.Contains("KyThiId", (await Save.Handle(Command(8))).Errors!.Keys);
        Assert.Contains("Nghe", (await Save.Handle(Command(11))).Errors!.Keys);
    }

    [Theory]
    [InlineData(false, 7.0)]
    [InlineData(true, 8.5)]
    public async Task Import_skips_or_overwrites_existing_result(bool overwrite, double expected)
    {
        await Save.Handle(Command(7));
        var file = ExcelHelper.CreateTemplate(ImportKetQuaThiCommand.Headers,
            ["TS0001", "KT0001", "8,5", "8.5", "8.5", "8.5", ""],
            ["TS9999", "KT0001", "5", "5", "5", "5", ""]);

        var result = await new ImportKetQuaThiHandler(_db.Context, Save)
            .Handle(new ImportKetQuaThiCommand(new MemoryStream(file), overwrite));

        Assert.Equal((overwrite ? 1 : 0, overwrite ? 0 : 1, 1), (result.Updated, result.Skipped, result.Errors!.Count));
        Assert.Equal((decimal)expected, (await Single()).DiemTrungBinh);
    }

    public void Dispose() => _db.Dispose();
}
