using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Data;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Application.Commands;

public class SaveKyThiCommand : ICommand<Result>
{
    public int Id { get; set; }
    public string? MaKyThi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên kỳ thi."), StringLength(150, ErrorMessage = "Tên tối đa 150 ký tự.")]
    public string? TenKyThi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày thi.")]
    public DateOnly? NgayThi { get; set; }

    [StringLength(200, ErrorMessage = "Địa điểm tối đa 200 ký tự.")]
    public string? DiaDiem { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn chứng chỉ.")]
    public int? ChungChiId { get; set; }
}

public record DeleteKyThiCommand(int Id) : ICommand<Result>;

public class SaveKyThiHandler(AppDbContext db) : ICommandHandler<SaveKyThiCommand, Result>
{
    public async Task<Result> Handle(SaveKyThiCommand command)
    {
        command.TenKyThi = Validation.Clean(command.TenKyThi);
        command.DiaDiem = Validation.Clean(command.DiaDiem);

        var errors = Validation.Check(command);
        if (errors.Count > 0) return Result.Invalid(errors);

        var chungChi = await db.ChungChis.FindAsync(command.ChungChiId!.Value);
        if (chungChi is null) return Result.Invalid(nameof(command.ChungChiId), "Chứng chỉ không tồn tại.");

        KyThi? entity;
        if (command.Id == 0)
        {
            entity = new KyThi { MaKyThi = await CodeGenerator.NextAsync(db.KyThis.Select(x => x.MaKyThi), "KT") };
            db.KyThis.Add(entity);
        }
        else
        {
            entity = await db.KyThis.FindAsync(command.Id);
            if (entity is null) return Result.Fail("Không tìm thấy kỳ thi.");
        }

        var doiChungChi = command.Id != 0 && entity.ChungChiId != chungChi.Id;
        entity.TenKyThi = command.TenKyThi!;
        entity.NgayThi = command.NgayThi!.Value;
        entity.DiaDiem = command.DiaDiem;
        entity.ChungChiId = chungChi.Id;

        if (doiChungChi)
            foreach (var ketQua in await db.KetQuaThis.Where(x => x.KyThiId == entity.Id).ToListAsync())
                ketQua.TinhDiem(chungChi.DiemDat);

        return await db.TrySaveAsync($"Đã lưu kỳ thi {entity.MaKyThi}.");
    }
}

public class DeleteKyThiHandler(AppDbContext db) : ICommandHandler<DeleteKyThiCommand, Result>
{
    public async Task<Result> Handle(DeleteKyThiCommand command)
    {
        var entity = await db.KyThis.FindAsync(command.Id);
        if (entity is null) return Result.Fail("Không tìm thấy kỳ thi.");
        if (await db.KetQuaThis.AnyAsync(x => x.KyThiId == command.Id))
            return Result.Fail("Không thể xóa: kỳ thi đã có kết quả.");

        db.KyThis.Remove(entity);
        return await db.TrySaveAsync($"Đã xóa kỳ thi {entity.MaKyThi}.");
    }
}
