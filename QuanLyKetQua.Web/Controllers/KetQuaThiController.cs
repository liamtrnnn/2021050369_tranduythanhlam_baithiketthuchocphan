using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Policy = "KetQuaThi.Xem")]
public class KetQuaThiController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public async Task<IActionResult> Index()
    {
        ViewBag.ChungChis = await Dispatcher.Query(new GetChungChiLookupQuery());
        return View((await Dispatcher.Query(new GetKetQuaThiLookupQuery())).KyThis);
    }

    public async Task<IActionResult> List(GetKetQuaThiListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    [HttpGet, Authorize(Policy = "KetQuaThi.Them")]
    public Task<IActionResult> Create() => Form(new SaveKetQuaThiCommand());

    [HttpPost, Authorize(Policy = "KetQuaThi.Them")]
    public Task<IActionResult> Create(SaveKetQuaThiCommand command)
    {
        command.Id = 0;
        return Execute(command);
    }

    [HttpGet, Authorize(Policy = "KetQuaThi.Sua")]
    public async Task<IActionResult> Edit(int id) =>
        await Dispatcher.Query(new GetKetQuaThiByIdQuery(id)) is { } model ? await Form(model) : NotFound();

    [HttpPost, Authorize(Policy = "KetQuaThi.Sua")]
    public Task<IActionResult> Edit(int id, SaveKetQuaThiCommand command)
    {
        command.Id = id;
        return id > 0 ? Execute(command) : Task.FromResult<IActionResult>(NotFound());
    }

    [HttpPost, Authorize(Policy = "KetQuaThi.Xoa")]
    public Task<IActionResult> Delete(int id) => Execute(new DeleteKetQuaThiCommand(id));

    [Authorize(Policy = "KetQuaThi.Import")]
    public async Task<IActionResult> Template() =>
        Excel(await Dispatcher.Query(new GetKetQuaThiTemplateQuery()), "mau-ket-qua-thi.xlsx");

    [HttpPost, Authorize(Policy = "KetQuaThi.Import")]
    public Task<IActionResult> Import(IFormFile? file, bool overwrite) =>
        ExecuteImport(file, stream => new ImportKetQuaThiCommand(stream, overwrite));

    private async Task<IActionResult> Form(SaveKetQuaThiCommand model)
    {
        ViewBag.Lookups = await Dispatcher.Query(new GetKetQuaThiLookupQuery());
        return PartialView("_Form", model);
    }
}
