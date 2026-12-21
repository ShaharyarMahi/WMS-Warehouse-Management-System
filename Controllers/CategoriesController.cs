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
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Category>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await db.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CategoryName).ToListAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Category>> GetById(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id, cancellationToken);
        return category is null ? NotFound() : Ok(category);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<Category>> Create(Category category, CancellationToken cancellationToken)
    {
        category.CategoryId = 0;
        if (string.IsNullOrWhiteSpace(category.CategoryName)) return BadRequest("Category name is required.");
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.CategoryId }, category);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Category category, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category.CategoryName)) return BadRequest("Category name is required.");
        var existing = await db.Categories.FindAsync([id], cancellationToken);
        if (existing is null) return NotFound();
        existing.CategoryName = category.CategoryName.Trim();
        existing.Description = category.Description?.Trim();
        existing.IsActive = category.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        if (await db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            return Conflict("Category cannot be deleted while products reference it.");
        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
