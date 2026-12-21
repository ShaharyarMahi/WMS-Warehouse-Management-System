using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;
using WMS_Warehouse_Management_System.Security;

namespace WMS_Warehouse_Management_System.Controllers;

[ApiController]
[Route("api/dispatches")]
[Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager + "," + WmsRoles.DispatchOfficer)]
public class GoodsDispatchesController(AppDbContext db, UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var dispatches = await db.GoodsDispatches.AsNoTracking().Include(d => d.Items)
            .ThenInclude(i => i.Product).OrderByDescending(d => d.DispatchDate).ToListAsync(cancellationToken);
        return Ok(dispatches.Select(MapDispatch));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var response = await FindDispatchResponse(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    private async Task<GoodsDispatchResponse?> FindDispatchResponse(int id, CancellationToken cancellationToken)
    {
        var dispatch = await db.GoodsDispatches.AsNoTracking().Include(d => d.Items)
            .ThenInclude(i => i.Product).FirstOrDefaultAsync(d => d.DispatchId == id, cancellationToken);
        return dispatch is null ? null : MapDispatch(dispatch);
    }

    private static GoodsDispatchResponse MapDispatch(GoodsDispatch dispatch)
        => new(dispatch.DispatchId, dispatch.DispatchNumber, dispatch.RecipientName, dispatch.RecipientAddress,
            dispatch.DispatchedByUserId, dispatch.ApprovedByUserId, dispatch.DispatchDate, dispatch.Status,
            dispatch.RejectionReason, dispatch.ApprovedAt,
            dispatch.Items.Select(item => new GoodsDispatchItemResponse(
                item.DispatchItemId, item.ProductId, item.Product.ProductName, item.Quantity)).ToList());

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.DispatchOfficer)]
    [HttpPost]
    public async Task<IActionResult> Create(GoodsDispatch dispatch, CancellationToken cancellationToken)
    {
        dispatch.DispatchId = 0;
        dispatch.DispatchedByUserId = userManager.GetUserId(User)!;
        if (string.IsNullOrWhiteSpace(dispatch.DispatchNumber)) return BadRequest("Dispatch number is required.");
        if (string.IsNullOrWhiteSpace(dispatch.RecipientName)) return BadRequest("Recipient name is required.");
        if (dispatch.Items.Count == 0) return BadRequest("At least one dispatch item is required.");
        foreach (var item in dispatch.Items)
        {
            item.DispatchItemId = 0;
            item.DispatchId = 0;
            if (item.Quantity <= 0) return BadRequest("Dispatch item quantities must be greater than zero.");
            if (!await db.Products.AnyAsync(p => p.ProductId == item.ProductId && p.IsActive, cancellationToken))
                return BadRequest("Dispatch contains an invalid product.");
        }
        dispatch.Status = "Pending";
        db.GoodsDispatches.Add(dispatch);
        await db.SaveChangesAsync(cancellationToken);
        var response = await FindDispatchResponse(dispatch.DispatchId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = dispatch.DispatchId }, response);
    }

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager)]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var actorId = userManager.GetUserId(User)!;
        var dispatch = await db.GoodsDispatches.Include(d => d.Items).FirstOrDefaultAsync(d => d.DispatchId == id, cancellationToken);
        if (dispatch is null) return NotFound();
        if (!dispatch.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return Conflict("Only pending dispatches can be approved.");
        foreach (var item in dispatch.Items)
        {
            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.ProductId == item.ProductId, cancellationToken);
            if (stock is null) return BadRequest("Stock record missing for a dispatch product.");
            if (stock.Quantity < item.Quantity) return BadRequest($"Insufficient stock for product ID {item.ProductId}. Available: {stock.Quantity}, requested: {item.Quantity}.");
        }
        foreach (var item in dispatch.Items)
        {
            var stock = await db.Stocks.FirstAsync(s => s.ProductId == item.ProductId, cancellationToken);
            stock.Quantity -= item.Quantity;
            stock.LastUpdated = DateTime.UtcNow;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId, UserId = actorId,
                MovementType = "OUT", Quantity = item.Quantity,
                ReferenceType = "GOODS_DISPATCH", ReferenceId = dispatch.DispatchId,
                Remarks = $"Dispatch {dispatch.DispatchNumber} approved"
            });
        }
        dispatch.Status = "Approved";
        dispatch.ApprovedByUserId = actorId;
        dispatch.ApprovedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(await FindDispatchResponse(id, cancellationToken));
    }

    [Authorize(Roles = WmsRoles.Admin + "," + WmsRoles.Manager)]
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] string reason, CancellationToken cancellationToken)
    {
        var dispatch = await db.GoodsDispatches.FindAsync([id], cancellationToken);
        if (dispatch is null) return NotFound();
        if (!dispatch.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase)) return Conflict("Only pending dispatches can be rejected.");
        dispatch.Status = "Rejected";
        dispatch.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await FindDispatchResponse(id, cancellationToken));
    }
}

public sealed record GoodsDispatchResponse(
    int DispatchId,
    string DispatchNumber,
    string RecipientName,
    string? RecipientAddress,
    string DispatchedByUserId,
    string? ApprovedByUserId,
    DateTime DispatchDate,
    string Status,
    string? RejectionReason,
    DateTime? ApprovedAt,
    List<GoodsDispatchItemResponse> Items);

public sealed record GoodsDispatchItemResponse(
    int DispatchItemId,
    int ProductId,
    string ProductName,
    int Quantity);

