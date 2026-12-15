using System.Collections.Concurrent;
using System.Text;
using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Контроллер формирования и временного скачивания PDF-отчетов.
/// </summary>
[Route("api/reports")]
public class ReportsController(DbRch2027FdbContext db) : BaseApiController
{
    // Потокобезопасное хранилище сформированных файлов в памяти с временем их истечения
    private static readonly ConcurrentDictionary<string, (byte[] Bytes, DateTime ExpiresAt)> _storage = new();

    /// <summary>
    /// Параметры запроса на экспорт отчета.
    /// </summary>
    public record ExportReportRequest(string ReportType, int? WorkshopId, DateTime? DateFrom, DateTime? DateTo);

    /// <summary>
    /// Генерирует PDF-отчет и возвращает временную одноразовую ссылку на скачивание (действует 15 секунд).
    /// </summary>
    [HttpPost("export")]
    [Authorize]
    public IActionResult GenerateExportLink([FromBody] ExportReportRequest req)
    {
        var eqCount = db.Equipments.Count();
        var woCount = db.WorkOrders.Count();
        var inRepair = db.Equipments.Count(e => e.Status == "в ремонте");

        // Формирование текстовых строк для вывода в PDF-документ
        var lines = new[]
        {
            "AO PMZ - IS TOiR-Prof Report",
            $"Period: {req.DateFrom:dd.MM.yyyy} - {req.DateTo:dd.MM.yyyy}",
            $"Total equipment: {eqCount}",
            $"In repair: {inRepair}",
            $"Total work orders: {woCount}",
            $"Generated at: {DateTime.Now:dd.MM.yyyy HH:mm:ss}"
        };

        // Генерация PDF в памяти и сохранение по уникальному токену на 15 секунд
        var pdfBytes = BuildSimplePdf(lines);
        var token = Guid.NewGuid().ToString("N");
        _storage[token] = (pdfBytes, DateTime.UtcNow.AddSeconds(15));

        var downloadUrl = $"{Request.Scheme}://{Request.Host}/api/reports/download/{token}";
        return Ok(ApiResponse<object>.Ok(new { download_url = downloadUrl, expires_in_seconds = 15 }, "Ссылка сформирована"));
    }

    /// <summary>
    /// Отдает сформированный PDF-файл по временному токену, если не истек срок действия ссылки.
    /// </summary>
    [HttpGet("download/{token}")]
    [AllowAnonymous]
    public IActionResult Download(string token)
    {
        if (!_storage.TryGetValue(token, out var entry) || DateTime.UtcNow > entry.ExpiresAt)
        {
            _storage.TryRemove(token, out _);
            return StatusCode(410, ApiResponse<object>.Fail("Срок действия ссылки (15 сек) истёк", "LINK_EXPIRED"));
        }

        return File(entry.Bytes, "application/pdf", $"report_{token[..8]}.pdf");
    }

    /// <summary>
    /// Собирает базовый одностраничный документ формата PDF 1.4 из массива текстовых строк.
    /// </summary>
    private static byte[] BuildSimplePdf(string[] lines)
    {
        // Формирование текстового потока PDF (шрифт Helvetica, 14pt, отступ 24pt между строками)
        var sbContent = new StringBuilder();
        sbContent.AppendLine("BT /F1 14 Tf 50 780 Td");
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sbContent.AppendLine("0 -24 Td");
            var safe = lines[i].Replace("(", "\\(").Replace(")", "\\)");
            sbContent.AppendLine($"({safe}) Tj");
        }
        sbContent.AppendLine("ET");
        var contentStr = sbContent.ToString();

        // Определение структуры PDF-объектов (каталог, страницы, страница A4, содержимое, шрифт)
        var objects = new List<string>
        {
            "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj",
            "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj",
            "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >> endobj",
            $"4 0 obj << /Length {Encoding.ASCII.GetByteCount(contentStr)} >> stream\n{contentStr}endstream endobj",
            "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj"
        };

        // Сборка итогового файла и расчет байтовых смещений для таблицы перекрестных ссылок (xref)
        var pdf = new StringBuilder();
        pdf.AppendLine("%PDF-1.4");
        var offsets = new List<int>();

        foreach (var obj in objects)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.AppendLine(obj);
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.AppendLine($"xref\n0 {objects.Count + 1}");
        pdf.AppendLine("0000000000 65535 f ");
        foreach (var off in offsets)
            pdf.AppendLine($"{off:D10} 00000 n ");

        pdf.AppendLine($"trailer << /Size {objects.Count + 1} /Root 1 0 R >>");
        pdf.AppendLine($"startxref\n{xrefOffset}\n%%EOF");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
