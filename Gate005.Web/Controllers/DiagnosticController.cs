using Gate005.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gate005.Web.Controllers;

[Authorize(Roles = "Reviewer")]
public sealed class DiagnosticController : Controller
{
    [HttpGet("/diagnostico")]
    public IActionResult Index()
    {
        return View(Diagnostic.IsReady(completed: 1, required: 1));
    }
}
