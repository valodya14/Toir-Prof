using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace API.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;


    protected int? CurrentWorkshopId =>
        int.TryParse(User.FindFirstValue("workshop_id"), out var id) ? id : null;

    protected int? CurrentBrigadeId =>
        int.TryParse(User.FindFirstValue("brigade_id"), out var id) ? id : null;
}