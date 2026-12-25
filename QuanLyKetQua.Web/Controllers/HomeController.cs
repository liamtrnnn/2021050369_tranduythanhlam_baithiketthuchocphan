using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKetQua.Web.Application.Abstractions;
using QuanLyKetQua.Web.Application.Queries;

namespace QuanLyKetQua.Web.Controllers;

public class HomeController(IDispatcher dispatcher) : AppController(dispatcher)
{
    public async Task<IActionResult> Index() => View(await Dispatcher.Query(new GetDashboardQuery()));

    [AllowAnonymous]
    public IActionResult Error() => Content("Đã xảy ra lỗi. Vui lòng quay lại trang chủ và thử lại.", "text/plain; charset=utf-8");
}
