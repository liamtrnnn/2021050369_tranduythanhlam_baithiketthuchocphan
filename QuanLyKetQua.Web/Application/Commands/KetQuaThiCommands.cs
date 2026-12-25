using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Commands;

public class SaveKetQuaThiCommand : ICommand<Result>
{
    private const string ScoreError = "Điểm từ 0 đến 10.";

    public int Id { get; set; }
    public string? MaKetQua { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn thí sinh.")]
    public int? ThiSinhId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn kỳ thi.")]
    public int? KyThiId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm Nghe."), Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ErrorMessage = ScoreError)]
    public decimal? Nghe { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm Nói."), Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ErrorMessage = ScoreError)]
    public decimal? Noi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm Đọc."), Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ErrorMessage = ScoreError)]
    public decimal? Doc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm Viết."), Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ErrorMessage = ScoreError)]
    public decimal? Viet { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public record DeleteKetQuaThiCommand(int Id) : ICommand<Result>;

public record ImportKetQuaThiCommand(Stream File, bool Overwrite) : ICommand<ImportResult>
{
    public static readonly string[] Headers = ["MaThiSinh", "MaKyThi", "Nghe", "Noi", "Doc", "Viet", "GhiChu"];
}

public class SaveKetQuaThiHandler(AppDbContext db) : ICommandHandler<SaveKetQuaThiCommand, Result>
{
    public async Task<Result> Handle(SaveKetQuaThiCommand command)
    {
        command.GhiChu = Validation.Clean(command.GhiChu);

        var errors = Validation.Check(command);
        if (errors.Count > 0) return Result.Invalid(errors);

        if (!await db.ThiSinhs.AnyAsync(x => x.Id == command.ThiSinhId))
            return Result.Invalid(nameof(command.ThiSinhId), "Thí sinh không tồn tại.");

        var diemDat = await db.KyThis.Where(x => x.Id == command.KyThiId)
            .Select(x => (decimal?)x.ChungChi.DiemDat).FirstOrDefaultAsync();
        if (diemDat is null)
            return Result.Invalid(nameof(command.KyThiId), "Kỳ thi không tồn tại.");

        if (await db.KetQuaThis.AnyAsync(x => x.ThiSinhId == command.ThiSinhId && x.KyThiId == command.KyThiId && x.Id != command.Id))
            return Result.Invalid(nameof(command.KyThiId), "Thí sinh đã có kết quả ở kỳ thi này.");

        KetQuaThi? entity;
        if (command.Id == 0)
        {
            entity = new KetQuaThi { MaKetQua = await CodeGenerator.NextAsync(db.KetQuaThis.Select(x => x.MaKetQua), "KQ") };
            db.KetQuaThis.Add(entity);
        }
        else
        {
            entity = await db.KetQuaThis.FindAsync(command.Id);
            if (entity is null) return Result.Fail("Không tìm thấy kết quả thi.");
        }

        entity.ThiSinhId = command.ThiSinhId!.Value;
        entity.KyThiId = command.KyThiId!.Value;
        entity.Nghe = command.Nghe!.Value;
        entity.Noi = command.Noi!.Value;
        entity.Doc = command.Doc!.Value;
        entity.Viet = command.Viet!.Value;
        entity.GhiChu = command.GhiChu;
        entity.TinhDiem(diemDat.Value);

        return await db.TrySaveAsync($"Đã lưu kết quả {entity.MaKetQua}: {entity.XepLoai}.");
    }
}

public class DeleteKetQuaThiHandler(AppDbContext db) : ICommandHandler<DeleteKetQuaThiCommand, Result>
{
    public async Task<Result> Handle(DeleteKetQuaThiCommand command)
    {
        var entity = await db.KetQuaThis.FindAsync(command.Id);
        if (entity is null) return Result.Fail("Không tìm thấy kết quả thi.");

        db.KetQuaThis.Remove(entity);
        return await db.TrySaveAsync($"Đã xóa kết quả {entity.MaKetQua}.");
    }
}

/// <summary>Trùng dữ liệu xét theo cặp (MaThiSinh, MaKyThi).</summary>
public class ImportKetQuaThiHandler(AppDbContext db, ICommandHandler<SaveKetQuaThiCommand, Result> save)
    : ICommandHandler<ImportKetQuaThiCommand, ImportResult>
{
    public async Task<ImportResult> Handle(ImportKetQuaThiCommand command)
    {
        var (rows, error) = ExcelHelper.Read(command.File, ImportKetQuaThiCommand.Headers);
        if (error is not null) return new ImportResult(false, error);

        int added = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        foreach (var row in rows)
        {
            var c = row.Cells;
            var thiSinhId = await db.ThiSinhs.Where(x => x.MaThiSinh == c[0]).Select(x => (int?)x.Id).FirstOrDefaultAsync();
            var kyThiId = await db.KyThis.Where(x => x.MaKyThi == c[1]).Select(x => (int?)x.Id).FirstOrDefaultAsync();
            if (thiSinhId is null || kyThiId is null)
            {
                errors.Add($"Dòng {row.Number}: không tìm thấy {(thiSinhId is null ? $"thí sinh \"{c[0]}\"" : $"kỳ thi \"{c[1]}\"")}.");
                continue;
            }

            var id = await db.KetQuaThis.Where(x => x.ThiSinhId == thiSinhId && x.KyThiId == kyThiId)
                .Select(x => x.Id).FirstOrDefaultAsync();
            if (id != 0 && !command.Overwrite)
            {
                skipped++;
                continue;
            }

            var result = await save.Handle(new SaveKetQuaThiCommand
            {
                Id = id,
                ThiSinhId = thiSinhId,
                KyThiId = kyThiId,
                Nghe = Score(c[2]),
                Noi = Score(c[3]),
                Doc = Score(c[4]),
                Viet = Score(c[5]),
                GhiChu = c[6]
            });

            if (!result.Ok) errors.Add($"Dòng {row.Number}: {result.Message}");
            else if (id == 0) added++;
            else updated++;
        }

        return ImportResult.Done(added, updated, skipped, errors);
    }

    // Chấp nhận cả "6.5" và "6,5"
    private static decimal? Score(string text) =>
        decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) ? value : null;
}
