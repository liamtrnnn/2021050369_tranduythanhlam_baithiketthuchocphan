using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Policy = "ChungChi.Xem")]
public class ChungChiController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public async Task<IActionResult> Index() => View(await Dispatcher.Query(new GetNgonNguListQuery()));

    public async Task<IActionResult> List(GetChungChiListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    [HttpGet, Authorize(Policy = "ChungChi.Them")]
    public IActionResult Create() => PartialView("_Form", new SaveChungChiCommand());

    [HttpPost, Authorize(Policy = "ChungChi.Them")]
    public Task<IActionResult> Create(SaveChungChiCommand command)
    {
        command.Id = 0;
        return Execute(command);
    }

    [HttpGet, Authorize(Policy = "ChungChi.Sua")]
    public async Task<IActionResult> Edit(int id) =>
        await Dispatcher.Query(new GetChungChiByIdQuery(id)) is { } model ? PartialView("_Form", model) : NotFound();

    [HttpPost, Authorize(Policy = "ChungChi.Sua")]
    public Task<IActionResult> Edit(int id, SaveChungChiCommand command)
    {
        command.Id = id;
        return id > 0 ? Execute(command) : Task.FromResult<IActionResult>(NotFound());
    }

    [HttpPost, Authorize(Policy = "ChungChi.Xoa")]
    public Task<IActionResult> Delete(int id) => Execute(new DeleteChungChiCommand(id));
}
