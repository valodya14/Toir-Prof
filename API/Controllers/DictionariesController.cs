using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;

[Authorize]
[Route("api")]
public class DictionariesController(DbRch2027FdbContext db) : BaseApiController
{
    [HttpGet("brigades")]
    public async Task<IActionResult> GetBrigades()
    {
        var list = await db.Brigades
            .OrderBy(b => b.Code)
            .Select(b => new { b.Id, b.Code, b.BrigadeName, b.Specialization, b.WorkshopId })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(list));
    }

    [HttpGet("materials")]
    public async Task<IActionResult> GetMaterials()
    {
        var list = await db.Materials
            .OrderBy(m => m.Article)
            .Select(m => new
            {
                m.Id,
                m.Article,
                m.MaterialName,
                m.Unit,
                m.StockQuantity,
                m.MinQuantity,
                m.StorageLocation,
                m.UnitPrice,
                is_low_stock = m.StockQuantity <= m.MinQuantity
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(list));
    }
}
