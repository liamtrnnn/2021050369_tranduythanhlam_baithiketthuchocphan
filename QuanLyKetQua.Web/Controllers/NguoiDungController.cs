using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Commands;
using QuanLyKetQua.Web.Application.Queries;
using QuanLyKetQua.Web.Domain;

namespace QuanLyKetQua.Web.Controllers;

[Authorize(Roles = Permissions.AdminRole)]
public class NguoiDungController(IDispatcher dispatcher) : AppController(dispatcher)
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await Dispatcher.Query(new GetRoleNamesQuery()));

    public async Task<IActionResult> List(GetUserListQuery query) => PartialView("_List", await Dispatcher.Query(query));

    [HttpGet]
    public Task<IActionResult> Create() => Form(new SaveUserCommand());

    [HttpPost]
    public Task<IActionResult> Create(SaveUserCommand command)
    {
        command.Id = null;
        command.CurrentUserId = CurrentUserId;
        return Execute(command);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id) =>
        await Dispatcher.Query(new GetUserByIdQuery(id)) is { } model ? await Form(model) : NotFound();

    [HttpPost]
    public Task<IActionResult> Edit(string id, SaveUserCommand command)
    {
        command.Id = id;
        command.CurrentUserId = CurrentUserId;
        return string.IsNullOrEmpty(id) ? Task.FromResult<IActionResult>(NotFound()) : Execute(command);
    }

    [HttpPost]
    public Task<IActionResult> Delete(string id) => Execute(new DeleteUserCommand(id, CurrentUserId));

    private async Task<IActionResult> Form(SaveUserCommand model)
    {
        ViewBag.Roles = await Dispatcher.Query(new GetRoleNamesQuery());
        return PartialView("_Form", model);
    }
}
