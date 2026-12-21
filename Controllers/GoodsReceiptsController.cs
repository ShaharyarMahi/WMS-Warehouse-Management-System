using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;
using WMS_Warehouse_Management_System.Security;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/receipts")]
[Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.ReceivingOfficer)]
public class GoodsReceiptsController(AppDbContext db, UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var receipts = await db.GoodsReceipts.AsNoTracking().Include(r => r.Supplier)
            .Include(r => r.Items).ThenInclude(i => i.Product)
            .OrderByDescending(r => r.ReceiptDate).ToListAsync(cancellationToken);
        return Ok(receipts.Select(MapReceipt));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var response = await FindReceiptResponse(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    private async Task<GoodsReceiptResponse?> FindReceiptResponse(int id, CancellationToken cancellationToken)
    {
        var receipt = await db.GoodsReceipts.AsNoTracking().Include(r => r.Supplier)
            .Include(r => r.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(r => r.ReceiptId == id, cancellationToken);
        return receipt is null ? null : MapReceipt(receipt);
    }

    private static GoodsReceiptResponse MapReceipt(GoodsReceipt receipt)
        => new(receipt.ReceiptId, receipt.ReceiptNumber, receipt.SupplierId, receipt.Supplier.SupplierName,
            receipt.ReceivedByUserId, receipt.ApprovedByUserId, receipt.ReceiptDate, receipt.Status,
            receipt.RejectionReason, receipt.ApprovedAt,
            receipt.Items.Select(item => new GoodsReceiptItemResponse(
                item.ReceiptItemId, item.ProductId, item.Product.ProductName, item.Quantity)).ToList());

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.ReceivingOfficer)]
    [HttpPost]
    public async Task<IActionResult> Create(GoodsReceipt receipt, CancellationToken cancellationToken)
    {
        receipt.ReceiptId = 0;
        receipt.ReceivedByUserId = userManager.GetUserId(User)!;
        if (string.IsNullOrWhiteSpace(receipt.ReceiptNumber)) return BadRequest("Receipt number is required.");
        if (!await db.Suppliers.AnyAsync(s => s.SupplierId == receipt.SupplierId && s.IsActive, cancellationToken))
            return BadRequest("Valid supplier is required.");
        if (receipt.Items.Count == 0) return BadRequest("At least one receipt item is required.");
        foreach (var item in receipt.Items)
        {
            item.ReceiptItemId = 0;
            item.ReceiptId = 0;
            if (item.Quantity <= 0) return BadRequest("Receipt item quantities must be greater than zero.");
            if (!await db.Products.AnyAsync(p => p.ProductId == item.ProductId && p.IsActive, cancellationToken))
                return BadRequest("Receipt contains an invalid product.");
        }
        receipt.Status = "Pending";
        db.GoodsReceipts.Add(receipt);
        await db.SaveChangesAsync(cancellationToken);
        var response = await FindReceiptResponse(receipt.ReceiptId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = receipt.ReceiptId }, response);
    }

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager)]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var actorId = userManager.GetUserId(User)!;
        var receipt = await db.GoodsReceipts.Include(r => r.Items).FirstOrDefaultAsync(r => r.ReceiptId == id, cancellationToken);
        if (receipt is null) return NotFound();
        if (!receipt.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return Conflict("Only pending receipts can be approved.");
        foreach (var item in receipt.Items)
        {
            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.ProductId == item.ProductId, cancellationToken);
            if (stock is null) return BadRequest("Stock record missing for a receipt product.");
            stock.Quantity += item.Quantity;
            stock.LastUpdated = DateTime.UtcNow;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId, UserId = actorId,
                MovementType = "IN", Quantity = item.Quantity,
                ReferenceType = "GOODS_RECEIPT", ReferenceId = receipt.ReceiptId,
                Remarks = $"Receipt {receipt.ReceiptNumber} approved"
            });
        }
        receipt.Status = "Approved";
        receipt.ApprovedByUserId = actorId;
        receipt.ApprovedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(await FindReceiptResponse(id, cancellationToken));
    }

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager)]
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] string reason, CancellationToken cancellationToken)
    {
        var receipt = await db.GoodsReceipts.FindAsync([id], cancellationToken);
        if (receipt is null) return NotFound();
        if (!receipt.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase)) return Conflict("Only pending receipts can be rejected.");
        receipt.Status = "Rejected";
        receipt.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await FindReceiptResponse(id, cancellationToken));
    }
}

public sealed record GoodsReceiptResponse(
    int ReceiptId,
    string ReceiptNumber,
    int SupplierId,
    string SupplierName,
    string ReceivedByUserId,
    string? ApprovedByUserId,
    DateTime ReceiptDate,
    string Status,
    string? RejectionReason,
    DateTime? ApprovedAt,
    List<GoodsReceiptItemResponse> Items);

public sealed record GoodsReceiptItemResponse(
    int ReceiptItemId,
    int ProductId,
    string ProductName,
    int Quantity);
