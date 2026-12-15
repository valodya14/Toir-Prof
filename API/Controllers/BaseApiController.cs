using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace API.Controllers;

/// <summary>
/// Базовый контроллер API с удобным доступом к данным текущего пользователя из JWT-токена.
/// </summary>
[ApiController]
public abstract class BaseApiController : ControllerBase
{
    /// <summary>
    /// Идентификатор текущего авторизованного пользователя.
    /// </summary>
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// Код роли текущего пользователя (например, admin, master, engineer, worker).
    /// </summary>
    protected string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    /// <summary>
    /// Идентификатор цеха, к которому привязан пользователь (если применимо).
    /// </summary>
    protected int? CurrentWorkshopId =>
        int.TryParse(User.FindFirstValue("workshop_id"), out var id) ? id : null;

    /// <summary>
    /// Идентификатор ремонтной бригады, в которой состоит пользователь (если применимо).
    /// </summary>
    protected int? CurrentBrigadeId =>
        int.TryParse(User.FindFirstValue("brigade_id"), out var id) ? id : null;
}
