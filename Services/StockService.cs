using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.DTOs;
using WMS_Warehouse_Management_System.EF;

namespace WMS_Warehouse_Management_System.Services;

public interface IStockService
{
    Task<IReadOnlyList<StockDto>> GetStocksAsync(CancellationToken cancellationToken);
    Task<StockDto?> GetStockByProductAsync(int productId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(CancellationToken cancellationToken);
}

public sealed class StockService(AppDbContext db, IMapper mapper) : IStockService
{
    public async Task<IReadOnlyList<StockDto>> GetStocksAsync(CancellationToken cancellationToken)
    {
        var stocks = await db.Stocks.AsNoTracking().Include(s => s.Product).ToListAsync(cancellationToken);
        return mapper.Map<List<StockDto>>(stocks);
    }

    public async Task<StockDto?> GetStockByProductAsync(int productId, CancellationToken cancellationToken)
    {
        var stock = await db.Stocks.AsNoTracking().Include(s => s.Product)
            .FirstOrDefaultAsync(s => s.ProductId == productId, cancellationToken);
        return stock is null ? null : mapper.Map<StockDto>(stock);
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(CancellationToken cancellationToken)
    {
        var movements = await db.StockMovements.AsNoTracking().Include(m => m.Product)
            .OrderByDescending(m => m.MovementDate).Take(500).ToListAsync(cancellationToken);
        return mapper.Map<List<StockMovementDto>>(movements);
    }
}
