using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;

namespace QuanLyKetQua.Web.Controllers;

public abstract class AppController(IDispatcher dispatcher) : Controller
{
    protected IDispatcher Dispatcher => dispatcher;

    protected async Task<IActionResult> Execute(ICommand<Result> command) =>
        Json(ModelState.IsValid ? await dispatcher.Send(command) : Result.Invalid(ModelErrors()));

    protected async Task<IActionResult> ExecuteImport(IFormFile? file, Func<Stream, ICommand<ImportResult>> command)
    {
        if (file is null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return Json(new ImportResult(false, "Vui lòng chọn file Excel (.xlsx)."));

        await using var stream = file.OpenReadStream();
        return Json(await dispatcher.Send(command(stream)));
    }

    protected FileContentResult Excel(byte[] content, string fileName) =>
        File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);

    private Dictionary<string, string> ModelErrors() => ModelState
        .Where(x => x.Value!.Errors.Count > 0)
        .ToDictionary(x => x.Key, x => x.Value!.Errors[0].ErrorMessage);
}
