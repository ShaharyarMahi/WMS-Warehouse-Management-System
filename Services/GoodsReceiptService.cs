using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.DTOs;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Services;

public interface IGoodsReceiptService
{
    Task<IReadOnlyList<GoodsReceiptDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<GoodsReceiptDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsReceiptDto>> CreateAsync(GoodsReceiptCreateDto receipt, string userId, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsReceiptDto>> ApproveAsync(int id, string actorId, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsReceiptDto>> RejectAsync(int id, string? reason, CancellationToken cancellationToken);
}

public sealed class GoodsReceiptService(AppDbContext db, IMapper mapper) : IGoodsReceiptService
{
    public async Task<IReadOnlyList<GoodsReceiptDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var receipts = await db.GoodsReceipts.AsNoTracking().Include(r => r.Supplier)
            .Include(r => r.Items).ThenInclude(i => i.Product)
            .OrderByDescending(r => r.ReceiptDate).ToListAsync(cancellationToken);
        return mapper.Map<List<GoodsReceiptDto>>(receipts);
    }

    public async Task<GoodsReceiptDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var receipt = await db.GoodsReceipts.AsNoTracking().Include(r => r.Supplier)
            .Include(r => r.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(r => r.ReceiptId == id, cancellationToken);
        return receipt is null ? null : mapper.Map<GoodsReceiptDto>(receipt);
    }

    public async Task<ServiceResult<GoodsReceiptDto>> CreateAsync(GoodsReceiptCreateDto request, string userId, CancellationToken cancellationToken)
    {
        var receipt = mapper.Map<GoodsReceipt>(request);
        receipt.ReceiptId = 0;
        receipt.ReceivedByUserId = userId;
        if (string.IsNullOrWhiteSpace(receipt.ReceiptNumber))
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "Receipt number is required.");
        if (!await db.Suppliers.AnyAsync(s => s.SupplierId == receipt.SupplierId && s.IsActive, cancellationToken))
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "Valid supplier is required.");
        if (receipt.Items.Count == 0)
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "At least one receipt item is required.");

        foreach (var item in receipt.Items)
        {
            item.ReceiptItemId = 0;
            item.ReceiptId = 0;
            if (item.Quantity <= 0)
                return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "Receipt item quantities must be greater than zero.");
            if (!await db.Products.AnyAsync(p => p.ProductId == item.ProductId && p.IsActive, cancellationToken))
                return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "Receipt contains an invalid product.");
        }

        receipt.Status = "Pending";
        db.GoodsReceipts.Add(receipt);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<GoodsReceiptDto>.Success((await GetByIdAsync(receipt.ReceiptId, cancellationToken))!);
    }

    public async Task<ServiceResult<GoodsReceiptDto>> ApproveAsync(int id, string actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var receipt = await db.GoodsReceipts.Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.ReceiptId == id, cancellationToken);
        if (receipt is null)
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.NotFound);
        if (!receipt.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Conflict, "Only pending receipts can be approved.");

        foreach (var item in receipt.Items)
        {
            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.ProductId == item.ProductId, cancellationToken);
            if (stock is null)
                return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Invalid, "Stock record missing for a receipt product.");

            stock.Quantity += item.Quantity;
            stock.LastUpdated = DateTime.UtcNow;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                UserId = actorId,
                MovementType = "IN",
                Quantity = item.Quantity,
                ReferenceType = "GOODS_RECEIPT",
                ReferenceId = receipt.ReceiptId,
                Remarks = $"Receipt {receipt.ReceiptNumber} approved"
            });
        }

        receipt.Status = "Approved";
        receipt.ApprovedByUserId = actorId;
        receipt.ApprovedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<GoodsReceiptDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }

    public async Task<ServiceResult<GoodsReceiptDto>> RejectAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        var receipt = await db.GoodsReceipts.FindAsync([id], cancellationToken);
        if (receipt is null)
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.NotFound);
        if (!receipt.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<GoodsReceiptDto>.Failure(ServiceError.Conflict, "Only pending receipts can be rejected.");

        receipt.Status = "Rejected";
        receipt.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<GoodsReceiptDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }
}
