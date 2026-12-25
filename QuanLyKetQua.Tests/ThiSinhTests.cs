using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Tests;

public class ThiSinhTests : IDisposable
{
    private readonly TestDb _db = new();

    private SaveThiSinhHandler Save => new(_db.Context);

    private static SaveThiSinhCommand Command(string cccd, string name = "Nguyễn Văn A") => new()
    {
        HoTen = name, NgaySinh = new DateOnly(2004, 1, 1), GioiTinh = "Nam", CCCD = cccd
    };

    private Task<PagedResult<ThiSinhDto>> List(GetThiSinhListQuery query) => new GetThiSinhListHandler(_db.Context).Handle(query);

    private Task<ImportResult> Import(bool overwrite, params string[][] rows)
    {
        var file = ExcelHelper.CreateTemplate(ImportThiSinhCommand.Headers, rows);
        return new ImportThiSinhHandler(_db.Context, Save).Handle(new ImportThiSinhCommand(new MemoryStream(file), overwrite));
    }

    [Fact]
    public async Task Save_generates_sequential_codes()
    {
        await Save.Handle(Command("000000000001"));
        await Save.Handle(Command("000000000002"));

        var codes = (await List(new())).Items.Select(x => x.MaThiSinh).Order();

        Assert.Equal(["TS0001", "TS0002"], codes);
    }

    [Fact]
    public async Task Save_rejects_invalid_and_duplicate_data()
    {
        await Save.Handle(Command("000000000001"));

        var duplicate = await Save.Handle(Command("000000000001"));
        var invalid = await Save.Handle(new SaveThiSinhCommand { CCCD = "12" });

        Assert.False(duplicate.Ok);
        Assert.Contains("CCCD", duplicate.Errors!.Keys);
        Assert.Equal(["CCCD", "GioiTinh", "HoTen", "NgaySinh"], invalid.Errors!.Keys.Order());
    }

    [Fact]
    public async Task List_filters_and_pages_on_server()
    {
        for (var i = 1; i <= 12; i++)
            await Save.Handle(Command($"{i:D12}", i <= 3 ? "Trần Bình" : "Lê An"));

        var page2 = await List(new() { Page = 2, PageSize = 5 });
        var search = await List(new() { Search = "Bình" });

        Assert.Equal((5, 12, 3, 6), (page2.Items.Count, page2.Total, page2.TotalPages, page2.FirstIndex));
        Assert.Equal(3, search.Total);
    }

    [Theory]
    [InlineData(false, "Tên cũ", 1, 0)]
    [InlineData(true, "Tên mới", 0, 1)]
    public async Task Import_handles_duplicates(bool overwrite, string expectedName, int skipped, int updated)
    {
        await Save.Handle(Command("000000000001", "Tên cũ"));

        var result = await Import(overwrite,
            ["Tên mới", "01/01/2004", "Nam", "000000000001", "", "", ""],
            ["Người thêm", "02/02/2004", "Nữ", "2", "", "", ""],
            ["Lỗi ngày", "2004", "Nữ", "000000000003", "", "", ""]);

        Assert.Equal((1, updated, skipped, 1), (result.Added, result.Updated, result.Skipped, result.Errors!.Count));
        Assert.Equal(expectedName, (await List(new() { Search = "000000000001" })).Items.Single().HoTen);
        Assert.Equal(1, (await List(new() { Search = "000000000002" })).Total);
    }

    public void Dispose() => _db.Dispose();
}
