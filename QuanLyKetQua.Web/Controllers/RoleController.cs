using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Roles = Permissions.AdminRole)]
public class RoleController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public IActionResult Index() => View();

    public async Task<IActionResult> List(GetRoleListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    [HttpGet]
    public IActionResult Create() => PartialView("_Form", new SaveRoleCommand());

    [HttpPost]
    public Task<IActionResult> Create(SaveRoleCommand command)
    {
        command.Id = null;
        return Execute(command);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id) =>
        await Dispatcher.Query(new GetRoleByIdQuery(id)) is { } model ? PartialView("_Form", model) : NotFound();

    [HttpPost]
    public Task<IActionResult> Edit(string id, SaveRoleCommand command)
    {
        command.Id = id;
        return string.IsNullOrEmpty(id) ? Task.FromResult<IActionResult>(NotFound()) : Execute(command);
    }

    [HttpPost]
    public Task<IActionResult> Delete(string id) => Execute(new DeleteRoleCommand(id));
}
