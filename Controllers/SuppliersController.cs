using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.Security;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.ReceivingOfficer)]
public class SuppliersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Supplier>>> GetAll(CancellationToken cancellationToken)
        => Ok(await db.Suppliers.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SupplierName).ToListAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Supplier>> GetById(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.SupplierId == id, cancellationToken);
        return supplier is null ? NotFound() : Ok(supplier);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPost]
    public async Task<ActionResult<Supplier>> Create(Supplier supplier, CancellationToken cancellationToken)
    {
        supplier.SupplierId = 0;
        if (string.IsNullOrWhiteSpace(supplier.SupplierName)) return BadRequest("Supplier name is required.");
        supplier.SupplierName = supplier.SupplierName.Trim();
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = supplier.SupplierId }, supplier);
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Supplier supplier, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplier.SupplierName)) return BadRequest("Supplier name is required.");
        var existing = await db.Suppliers.FindAsync([id], cancellationToken);
        if (existing is null) return NotFound();
        existing.SupplierName = supplier.SupplierName.Trim();
        existing.ContactPerson = supplier.ContactPerson?.Trim();
        existing.Email = supplier.Email?.Trim();
        existing.Phone = supplier.Phone?.Trim();
        existing.Address = supplier.Address?.Trim();
        existing.IsActive = supplier.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = WmsRoles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.FindAsync([id], cancellationToken);
        if (supplier is null) return NotFound();
        if (await db.GoodsReceipts.AnyAsync(r => r.SupplierId == id, cancellationToken))
            return Conflict("Supplier cannot be deleted while receipts reference it.");
        db.Suppliers.Remove(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
