using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Commands;

public class SaveChungChiCommand : ICommand<Result>
{
    public int Id { get; set; }
    public string? MaChungChi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên chứng chỉ."), StringLength(150, ErrorMessage = "Tên tối đa 150 ký tự.")]
    public string? TenChungChi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngôn ngữ."), StringLength(50, ErrorMessage = "Ngôn ngữ tối đa 50 ký tự.")]
    public string? NgonNgu { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập bậc."), StringLength(20, ErrorMessage = "Bậc tối đa 20 ký tự.")]
    public string? Bac { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập điểm đạt."),
     Range(typeof(decimal), "0", "10", ParseLimitsInInvariantCulture = true, ErrorMessage = "Điểm đạt từ 0 đến 10.")]
    public decimal? DiemDat { get; set; }
}

public record DeleteChungChiCommand(int Id) : ICommand<Result>;

public class SaveChungChiHandler(AppDbContext db) : ICommandHandler<SaveChungChiCommand, Result>
{
    public async Task<Result> Handle(SaveChungChiCommand command)
    {
        command.TenChungChi = Validation.Clean(command.TenChungChi);
        command.NgonNgu = Validation.Clean(command.NgonNgu);
        command.Bac = Validation.Clean(command.Bac);

        var errors = Validation.Check(command);
        if (errors.Count > 0) return Result.Invalid(errors);

        ChungChi? entity;
        if (command.Id == 0)
        {
            entity = new ChungChi { MaChungChi = await CodeGenerator.NextAsync(db.ChungChis.Select(x => x.MaChungChi), "CC") };
            db.ChungChis.Add(entity);
        }
        else
        {
            entity = await db.ChungChis.FindAsync(command.Id);
            if (entity is null) return Result.Fail("Không tìm thấy chứng chỉ.");
        }

        var doiDiemDat = command.Id != 0 && entity.DiemDat != command.DiemDat;
        entity.TenChungChi = command.TenChungChi!;
        entity.NgonNgu = command.NgonNgu!;
        entity.Bac = command.Bac!;
        entity.DiemDat = command.DiemDat!.Value;

        if (doiDiemDat)
            foreach (var ketQua in await db.KetQuaThis.Where(x => x.KyThi.ChungChiId == entity.Id).ToListAsync())
                ketQua.TinhDiem(entity.DiemDat);

        return await db.TrySaveAsync($"Đã lưu chứng chỉ {entity.MaChungChi}.");
    }
}

public class DeleteChungChiHandler(AppDbContext db) : ICommandHandler<DeleteChungChiCommand, Result>
{
    public async Task<Result> Handle(DeleteChungChiCommand command)
    {
        var entity = await db.ChungChis.FindAsync(command.Id);
        if (entity is null) return Result.Fail("Không tìm thấy chứng chỉ.");
        if (await db.KyThis.AnyAsync(x => x.ChungChiId == command.Id))
            return Result.Fail("Không thể xóa: chứng chỉ đang có kỳ thi.");

        db.ChungChis.Remove(entity);
        return await db.TrySaveAsync($"Đã xóa chứng chỉ {entity.MaChungChi}.");
    }
}
