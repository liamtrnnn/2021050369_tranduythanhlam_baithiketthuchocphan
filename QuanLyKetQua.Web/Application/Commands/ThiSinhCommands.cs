using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Commands;

/// <summary>Id = 0 là thêm mới (mã tự sinh), ngược lại là cập nhật.</summary>
public class SaveThiSinhCommand : ICommand<Result>
{
    public int Id { get; set; }
    public string? MaThiSinh { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? HoTen { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày sinh.")]
    public DateOnly? NgaySinh { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giới tính."), RegularExpression("Nam|Nữ", ErrorMessage = "Giới tính phải là Nam hoặc Nữ.")]
    public string? GioiTinh { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập CCCD."), RegularExpression(@"\d{12}", ErrorMessage = "CCCD phải gồm đúng 12 chữ số.")]
    public string? CCCD { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
    public string? Email { get; set; }

    [RegularExpression(@"0\d{9,10}", ErrorMessage = "Số điện thoại gồm 10-11 chữ số, bắt đầu bằng 0.")]
    public string? SoDienThoai { get; set; }

    [StringLength(30, ErrorMessage = "Lớp tối đa 30 ký tự.")]
    public string? Lop { get; set; }
}

public record DeleteThiSinhCommand(int Id) : ICommand<Result>;

public record ImportThiSinhCommand(Stream File, bool Overwrite) : ICommand<ImportResult>
{
    public static readonly string[] Headers = ["HoTen", "NgaySinh", "GioiTinh", "CCCD", "Email", "SoDienThoai", "Lop"];
}

public class SaveThiSinhHandler(AppDbContext db) : ICommandHandler<SaveThiSinhCommand, Result>
{
    public async Task<Result> Handle(SaveThiSinhCommand command)
    {
        command.HoTen = Validation.Clean(command.HoTen);
        command.CCCD = Validation.Clean(command.CCCD);
        command.Email = Validation.Clean(command.Email);
        command.SoDienThoai = Validation.Clean(command.SoDienThoai);
        command.Lop = Validation.Clean(command.Lop);

        var errors = Validation.Check(command);
        if (command.NgaySinh is { } ngaySinh && (ngaySinh.Year < 1900 || ngaySinh >= DateOnly.FromDateTime(DateTime.Today)))
            errors[nameof(command.NgaySinh)] = "Ngày sinh không hợp lệ.";
        if (errors.Count > 0) return Result.Invalid(errors);

        if (await db.ThiSinhs.AnyAsync(x => x.CCCD == command.CCCD && x.Id != command.Id))
            return Result.Invalid(nameof(command.CCCD), "CCCD đã tồn tại.");

        ThiSinh? entity;
        if (command.Id == 0)
        {
            entity = new ThiSinh { MaThiSinh = await CodeGenerator.NextAsync(db.ThiSinhs.Select(x => x.MaThiSinh), "TS") };
            db.ThiSinhs.Add(entity);
        }
        else
        {
            entity = await db.ThiSinhs.FindAsync(command.Id);
            if (entity is null) return Result.Fail("Không tìm thấy thí sinh.");
        }

        entity.HoTen = command.HoTen!;
        entity.NgaySinh = command.NgaySinh!.Value;
        entity.GioiTinh = command.GioiTinh!;
        entity.CCCD = command.CCCD!;
        entity.Email = command.Email;
        entity.SoDienThoai = command.SoDienThoai;
        entity.Lop = command.Lop;

        return await db.TrySaveAsync($"Đã lưu thí sinh {entity.MaThiSinh}.");
    }
}

public class DeleteThiSinhHandler(AppDbContext db) : ICommandHandler<DeleteThiSinhCommand, Result>
{
    public async Task<Result> Handle(DeleteThiSinhCommand command)
    {
        var entity = await db.ThiSinhs.FindAsync(command.Id);
        if (entity is null) return Result.Fail("Không tìm thấy thí sinh.");
        if (await db.KetQuaThis.AnyAsync(x => x.ThiSinhId == command.Id))
            return Result.Fail("Không thể xóa: thí sinh đã có kết quả thi.");

        db.ThiSinhs.Remove(entity);
        return await db.TrySaveAsync($"Đã xóa thí sinh {entity.MaThiSinh}.");
    }
}

/// <summary>Trùng dữ liệu xét theo CCCD. Mỗi dòng đi qua đúng luật của SaveThiSinhHandler.</summary>
public class ImportThiSinhHandler(AppDbContext db, ICommandHandler<SaveThiSinhCommand, Result> save)
    : ICommandHandler<ImportThiSinhCommand, ImportResult>
{
    public async Task<ImportResult> Handle(ImportThiSinhCommand command)
    {
        var (rows, error) = ExcelHelper.Read(command.File, ImportThiSinhCommand.Headers);
        if (error is not null) return new ImportResult(false, error);

        int added = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        foreach (var row in rows)
        {
            var c = row.Cells;
            // Ô kiểu số bị Excel cắt số 0 đầu
            var cccd = c[3].Length is > 0 and < 12 && c[3].All(char.IsDigit) ? c[3].PadLeft(12, '0') : c[3];

            if (!DateOnly.TryParseExact(c[1], ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var ngaySinh))
            {
                errors.Add($"Dòng {row.Number}: Ngày sinh phải theo dạng dd/MM/yyyy.");
                continue;
            }

            var id = await db.ThiSinhs.Where(x => x.CCCD == cccd).Select(x => x.Id).FirstOrDefaultAsync();
            if (id != 0 && !command.Overwrite)
            {
                skipped++;
                continue;
            }

            var result = await save.Handle(new SaveThiSinhCommand
            {
                Id = id,
                HoTen = c[0],
                NgaySinh = ngaySinh,
                GioiTinh = c[2],
                CCCD = cccd,
                Email = c[4],
                SoDienThoai = c[5],
                Lop = c[6]
            });

            if (!result.Ok) errors.Add($"Dòng {row.Number}: {result.Message}");
            else if (id == 0) added++;
            else updated++;
        }

        return ImportResult.Done(added, updated, skipped, errors);
    }
}
