using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS_Warehouse_Management_System.Security;

namespace WMS_Warehouse_Management_System.Controllers;

public class HomeController : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Index() => View();

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpGet("/admin")]
    public IActionResult Admin()
    {
        ViewData["RoleCount"] = WmsRoles.All.Length;
        return View("~/Views/Admin/Index.cshtml");
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpGet("/admin/users")]
    public IActionResult Users() => View("~/Views/Admin/Users.cshtml");

    [Authorize(Roles = WmsRoles.Manager)]
    [HttpGet("/manager")]
    public IActionResult Manager() => View("~/Views/Manager/Index.cshtml");

    [AllowAnonymous]
    [HttpGet("/manager-preview")]
    public IActionResult ManagerPreview()
    {
        ViewData["PreviewMode"] = true;
        return View("~/Views/Manager/Index.cshtml");
    }

    [Authorize(Roles = WmsRoles.ReceivingOfficer)]
    [HttpGet("/receiving-officer")]
    public IActionResult ReceivingOfficer() => View("~/Views/ReceivingOfficer/Index.cshtml");

    [Authorize(Roles = WmsRoles.DispatchOfficer)]
    [HttpGet("/dispatch-officer")]
    public IActionResult DispatchOfficer() => View("~/Views/DispatchOfficer/Index.cshtml");
}
