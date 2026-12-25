using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace QuanLyKetQua.Web.Application.Abstractions;

public record Result(bool Ok, string Message, IDictionary<string, string>? Errors = null)
{
    public static Result Success(string message) => new(true, message);
    public static Result Fail(string message) => new(false, message);
    public static Result Invalid(IDictionary<string, string> errors) => new(false, string.Join(" ", errors.Values.Distinct()), errors);
    public static Result Invalid(string field, string message) => Invalid(new Dictionary<string, string> { [field] = message });
}

public static class Validation
{
    public static Dictionary<string, string> Check(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results
            .GroupBy(r => r.MemberNames.FirstOrDefault() ?? "")
            .ToDictionary(g => g.Key, g => g.First().ErrorMessage!);
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public static class CodeGenerator
{
    /// <summary>Mã lớn nhất hiện có + 1, ví dụ TS0001, TS0002...</summary>
    public static async Task<string> NextAsync(IQueryable<string> codes, string prefix)
    {
        var last = await codes.Where(c => c.StartsWith(prefix))
            .OrderByDescending(c => c.Length).ThenByDescending(c => c)
            .FirstOrDefaultAsync();
        var number = last is not null && int.TryParse(last[prefix.Length..], out var value) ? value : 0;
        return $"{prefix}{number + 1:D4}";
    }
}

public static class DbContextExtensions
{
    public static async Task<Result> TrySaveAsync(this DbContext db, string successMessage)
    {
        try
        {
            await db.SaveChangesAsync();
            return Result.Success(successMessage);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return Result.Fail("Không lưu được do dữ liệu bị trùng hoặc đang được liên kết. Vui lòng tải lại và thử lại.");
        }
    }
}

public abstract class ListQuery
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public interface IPagedResult
{
    int Page { get; }
    int PageSize { get; }
    int Total { get; }
    int TotalPages { get; }
}

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int Total) : IPagedResult
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));

    /// <summary>STT của dòng đầu tiên trong trang (không lưu DB).</summary>
    public int FirstIndex => (Page - 1) * PageSize + 1;
}

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> source, ListQuery query)
    {
        var size = Math.Clamp(query.PageSize, 1, 100);
        var total = await source.CountAsync();
        var page = Math.Clamp(query.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
        var items = await source.Skip((page - 1) * size).Take(size).ToListAsync();
        return new PagedResult<T>(items, page, size, total);
    }
}
