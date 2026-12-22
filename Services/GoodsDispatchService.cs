using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.DTOs;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Services;

public interface IGoodsDispatchService
{
    Task<IReadOnlyList<GoodsDispatchDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<GoodsDispatchDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsDispatchDto>> CreateAsync(GoodsDispatchCreateDto dispatch, string userId, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsDispatchDto>> ApproveAsync(int id, string actorId, CancellationToken cancellationToken);
    Task<ServiceResult<GoodsDispatchDto>> RejectAsync(int id, string? reason, CancellationToken cancellationToken);
}

public sealed class GoodsDispatchService(AppDbContext db, IMapper mapper) : IGoodsDispatchService
{
    public async Task<IReadOnlyList<GoodsDispatchDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var dispatches = await db.GoodsDispatches.AsNoTracking().Include(d => d.Items)
            .ThenInclude(i => i.Product).OrderByDescending(d => d.DispatchDate).ToListAsync(cancellationToken);
        return mapper.Map<List<GoodsDispatchDto>>(dispatches);
    }

    public async Task<GoodsDispatchDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var dispatch = await db.GoodsDispatches.AsNoTracking().Include(d => d.Items)
            .ThenInclude(i => i.Product).FirstOrDefaultAsync(d => d.DispatchId == id, cancellationToken);
        return dispatch is null ? null : mapper.Map<GoodsDispatchDto>(dispatch);
    }

    public async Task<ServiceResult<GoodsDispatchDto>> CreateAsync(GoodsDispatchCreateDto request, string userId, CancellationToken cancellationToken)
    {
        var dispatch = mapper.Map<GoodsDispatch>(request);
        dispatch.DispatchId = 0;
        dispatch.DispatchedByUserId = userId;
        if (string.IsNullOrWhiteSpace(dispatch.DispatchNumber))
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "Dispatch number is required.");
        if (string.IsNullOrWhiteSpace(dispatch.RecipientName))
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "Recipient name is required.");
        if (dispatch.Items.Count == 0)
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "At least one dispatch item is required.");

        foreach (var item in dispatch.Items)
        {
            item.DispatchItemId = 0;
            item.DispatchId = 0;
            if (item.Quantity <= 0)
                return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "Dispatch item quantities must be greater than zero.");
            if (!await db.Products.AnyAsync(p => p.ProductId == item.ProductId && p.IsActive, cancellationToken))
                return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "Dispatch contains an invalid product.");
        }

        dispatch.Status = "Pending";
        db.GoodsDispatches.Add(dispatch);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<GoodsDispatchDto>.Success((await GetByIdAsync(dispatch.DispatchId, cancellationToken))!);
    }

    public async Task<ServiceResult<GoodsDispatchDto>> ApproveAsync(int id, string actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var dispatch = await db.GoodsDispatches.Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DispatchId == id, cancellationToken);
        if (dispatch is null)
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.NotFound);
        if (!dispatch.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Conflict, "Only pending dispatches can be approved.");

        foreach (var item in dispatch.Items)
        {
            var stock = await db.Stocks.FirstOrDefaultAsync(s => s.ProductId == item.ProductId, cancellationToken);
            if (stock is null)
                return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid, "Stock record missing for a dispatch product.");
            if (stock.Quantity < item.Quantity)
                return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Invalid,
                    $"Insufficient stock for product ID {item.ProductId}. Available: {stock.Quantity}, requested: {item.Quantity}.");
        }

        foreach (var item in dispatch.Items)
        {
            var stock = await db.Stocks.FirstAsync(s => s.ProductId == item.ProductId, cancellationToken);
            stock.Quantity -= item.Quantity;
            stock.LastUpdated = DateTime.UtcNow;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                UserId = actorId,
                MovementType = "OUT",
                Quantity = item.Quantity,
                ReferenceType = "GOODS_DISPATCH",
                ReferenceId = dispatch.DispatchId,
                Remarks = $"Dispatch {dispatch.DispatchNumber} approved"
            });
        }

        dispatch.Status = "Approved";
        dispatch.ApprovedByUserId = actorId;
        dispatch.ApprovedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<GoodsDispatchDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }

    public async Task<ServiceResult<GoodsDispatchDto>> RejectAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        var dispatch = await db.GoodsDispatches.FindAsync([id], cancellationToken);
        if (dispatch is null)
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.NotFound);
        if (!dispatch.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<GoodsDispatchDto>.Failure(ServiceError.Conflict, "Only pending dispatches can be rejected.");

        dispatch.Status = "Rejected";
        dispatch.RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<GoodsDispatchDto>.Success((await GetByIdAsync(id, cancellationToken))!);
    }
}
