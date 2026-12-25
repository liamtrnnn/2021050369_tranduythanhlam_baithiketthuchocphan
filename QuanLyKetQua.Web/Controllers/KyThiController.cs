using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Policy = "KyThi.Xem")]
public class KyThiController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public async Task<IActionResult> Index() => View(await Dispatcher.Query(new GetChungChiLookupQuery()));

    public async Task<IActionResult> List(GetKyThiListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    [HttpGet, Authorize(Policy = "KyThi.Them")]
    public Task<IActionResult> Create() => Form(new SaveKyThiCommand());

    [HttpPost, Authorize(Policy = "KyThi.Them")]
    public Task<IActionResult> Create(SaveKyThiCommand command)
    {
        command.Id = 0;
        return Execute(command);
    }

    [HttpGet, Authorize(Policy = "KyThi.Sua")]
    public async Task<IActionResult> Edit(int id) =>
        await Dispatcher.Query(new GetKyThiByIdQuery(id)) is { } model ? await Form(model) : NotFound();

    [HttpPost, Authorize(Policy = "KyThi.Sua")]
    public Task<IActionResult> Edit(int id, SaveKyThiCommand command)
    {
        command.Id = id;
        return id > 0 ? Execute(command) : Task.FromResult<IActionResult>(NotFound());
    }

    [HttpPost, Authorize(Policy = "KyThi.Xoa")]
    public Task<IActionResult> Delete(int id) => Execute(new DeleteKyThiCommand(id));

    private async Task<IActionResult> Form(SaveKyThiCommand model)
    {
        ViewBag.ChungChis = await Dispatcher.Query(new GetChungChiLookupQuery());
        return PartialView("_Form", model);
    }
}
