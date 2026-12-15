using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Контроллер Server-Sent Events (SSE) для push-уведомлений и обновления дашборда в реальном времени.
/// </summary>
[Route("api/events")]
public class EventsController : ControllerBase
{
    /// <summary>
    /// Открывает постоянный поток событий (text/event-stream) для веб-клиента.
    /// </summary>
    [HttpGet("stream")]
    [AllowAnonymous]
    public async Task Stream(CancellationToken ct)
    {
        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");

        // Отправка начального подтверждения соединения
        await Response.WriteAsync($"data: {JsonSerializer.Serialize(new { type = "connected", timestamp = DateTime.Now })}\n\n", ct);
        await Response.Body.FlushAsync(ct);

        // Периодическая отправка heartbeat-событий для синхронизации данных и проверки связи
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(10000, ct);
            var payload = JsonSerializer.Serialize(new { type = "sync", timestamp = DateTime.Now });
            await Response.WriteAsync($"data: {payload}\n\n", ct);
            await Response.Body.FlushAsync(ct);
        }
    }
}
