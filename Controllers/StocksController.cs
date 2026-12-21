using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.Security;
using WMS_Warehouse_Management_System.EF;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.ReceivingOfficer + "," + WmsRoles.DispatchOfficer)]
public class StocksController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var stocks = await db.Stocks.AsNoTracking().Include(s => s.Product)
            .Select(s => new { s.StockId, s.ProductId, ProductName = s.Product.ProductName,
                s.Product.SKU, s.Quantity, s.LastUpdated }).ToListAsync(cancellationToken);
        return Ok(stocks);
    }

    [HttpGet("{productId:int}")]
    public async Task<IActionResult> GetByProduct(int productId, CancellationToken cancellationToken)
    {
        var stock = await db.Stocks.AsNoTracking().Include(s => s.Product)
            .Where(s => s.ProductId == productId)
            .Select(s => new { s.StockId, s.ProductId, ProductName = s.Product.ProductName,
                s.Product.SKU, s.Quantity, s.LastUpdated }).FirstOrDefaultAsync(cancellationToken);
        return stock is null ? NotFound() : Ok(stock);
    }

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.DispatchOfficer)]
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(CancellationToken cancellationToken)
        => Ok(await db.StockMovements.AsNoTracking().Include(m => m.Product)
            .OrderByDescending(m => m.MovementDate).Take(500)
            .Select(m => new { m.StockMovementId, m.ProductId, ProductName = m.Product.ProductName,
                m.UserId, m.MovementType, m.Quantity, m.ReferenceType, m.ReferenceId,
                m.MovementDate, m.Remarks }).ToListAsync(cancellationToken));
}
