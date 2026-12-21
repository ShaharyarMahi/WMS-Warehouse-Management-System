using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.Security;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.ReceivingOfficer + "," + WmsRoles.DispatchOfficer)]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetAll(CancellationToken cancellationToken)
    {
        var products = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.ProductName)
            .Select(p => new {
                p.ProductId, p.ProductName, p.SKU, p.Description, p.UnitOfMeasure,
                p.MinimumStockLevel, p.CategoryId, CategoryName = p.Category.CategoryName,
                p.IsActive
            }).ToListAsync(cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.ProductId == id)
            .Select(p => new {
                p.ProductId, p.ProductName, p.SKU, p.Description, p.UnitOfMeasure,
                p.MinimumStockLevel, p.CategoryId, CategoryName = p.Category.CategoryName,
                p.IsActive
            }).FirstOrDefaultAsync(cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product product, CancellationToken cancellationToken)
    {
        product.ProductId = 0;
        if (string.IsNullOrWhiteSpace(product.ProductName) || string.IsNullOrWhiteSpace(product.SKU))
            return BadRequest("Product name and SKU are required.");
        if (product.MinimumStockLevel < 0) return BadRequest("Minimum stock level cannot be negative.");
        if (!await db.Categories.AnyAsync(c => c.CategoryId == product.CategoryId && c.IsActive, cancellationToken))
            return BadRequest("Valid category is required.");
        product.ProductName = product.ProductName.Trim();
        product.SKU = product.SKU.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        db.Stocks.Add(new Stock { ProductId = product.ProductId, Quantity = 0 });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product product, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(product.ProductName) || string.IsNullOrWhiteSpace(product.SKU))
            return BadRequest("Product name and SKU are required.");
        if (product.MinimumStockLevel < 0) return BadRequest("Minimum stock level cannot be negative.");
        var existing = await db.Products.FindAsync([id], cancellationToken);
        if (existing is null) return NotFound();
        if (!await db.Categories.AnyAsync(c => c.CategoryId == product.CategoryId && c.IsActive, cancellationToken))
            return BadRequest("Valid category is required.");
        existing.ProductName = product.ProductName.Trim();
        existing.SKU = product.SKU.Trim();
        existing.Description = product.Description?.Trim();
        existing.UnitOfMeasure = product.UnitOfMeasure.Trim();
        existing.MinimumStockLevel = product.MinimumStockLevel;
        existing.CategoryId = product.CategoryId;
        existing.IsActive = product.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
