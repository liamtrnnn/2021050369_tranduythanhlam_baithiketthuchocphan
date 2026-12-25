using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Policy = "ThiSinh.Xem")]
public class ThiSinhController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public async Task<IActionResult> Index() => View(await Dispatcher.Query(new GetLopListQuery()));

    public async Task<IActionResult> List(GetThiSinhListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    public async Task<IActionResult> Details(int id) =>
        await Dispatcher.Query(new GetThiSinhDetailQuery(id)) is { } model ? PartialView("_Details", model) : NotFound();

    [HttpGet, Authorize(Policy = "ThiSinh.Them")]
    public IActionResult Create() => PartialView("_Form", new SaveThiSinhCommand());

    [HttpPost, Authorize(Policy = "ThiSinh.Them")]
    public Task<IActionResult> Create(SaveThiSinhCommand command)
    {
        command.Id = 0;
        return Execute(command);
    }

    [HttpGet, Authorize(Policy = "ThiSinh.Sua")]
    public async Task<IActionResult> Edit(int id) =>
        await Dispatcher.Query(new GetThiSinhByIdQuery(id)) is { } model ? PartialView("_Form", model) : NotFound();

    [HttpPost, Authorize(Policy = "ThiSinh.Sua")]
    public Task<IActionResult> Edit(int id, SaveThiSinhCommand command)
    {
        command.Id = id;
        return id > 0 ? Execute(command) : Task.FromResult<IActionResult>(NotFound());
    }

    [HttpPost, Authorize(Policy = "ThiSinh.Xoa")]
    public Task<IActionResult> Delete(int id) => Execute(new DeleteThiSinhCommand(id));

    [Authorize(Policy = "ThiSinh.Import")]
    public async Task<IActionResult> Template() =>
        Excel(await Dispatcher.Query(new GetThiSinhTemplateQuery()), "mau-thi-sinh.xlsx");

    [HttpPost, Authorize(Policy = "ThiSinh.Import")]
    public Task<IActionResult> Import(IFormFile? file, bool overwrite) =>
        ExecuteImport(file, stream => new ImportThiSinhCommand(stream, overwrite));
}
