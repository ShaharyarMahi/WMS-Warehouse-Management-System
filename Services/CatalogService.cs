using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WMS_Warehouse_Management_System.DTOs;
using WMS_Warehouse_Management_System.EF;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<CategoryDto?> GetCategoryAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<CategoryDto>> CreateCategoryAsync(CategorySaveDto category, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> UpdateCategoryAsync(int id, CategorySaveDto category, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteCategoryAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken);
    Task<ProductDto?> GetProductAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<ProductDto>> CreateProductAsync(ProductSaveDto product, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> UpdateProductAsync(int id, ProductSaveDto product, CancellationToken cancellationToken);

    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken);
    Task<SupplierDto?> GetSupplierAsync(int id, CancellationToken cancellationToken);
    Task<ServiceResult<SupplierDto>> CreateSupplierAsync(SupplierSaveDto supplier, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> UpdateSupplierAsync(int id, SupplierSaveDto supplier, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteSupplierAsync(int id, CancellationToken cancellationToken);
}

public sealed class CatalogService(AppDbContext db, IMapper mapper) : ICatalogService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking().Where(c => c.IsActive)
            .OrderBy(c => c.CategoryName).ToListAsync(cancellationToken);
        return mapper.Map<List<CategoryDto>>(categories);
    }

    public async Task<CategoryDto?> GetCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryId == id, cancellationToken);
        return category is null ? null : mapper.Map<CategoryDto>(category);
    }

    public async Task<ServiceResult<CategoryDto>> CreateCategoryAsync(CategorySaveDto category, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category.CategoryName))
            return ServiceResult<CategoryDto>.Failure(ServiceError.Invalid, "Category name is required.");

        var entity = mapper.Map<Category>(category);
        db.Categories.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<CategoryDto>.Success(mapper.Map<CategoryDto>(entity));
    }

    public async Task<ServiceResult<bool>> UpdateCategoryAsync(int id, CategorySaveDto category, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category.CategoryName))
            return ServiceResult<bool>.Failure(ServiceError.Invalid, "Category name is required.");

        var existing = await db.Categories.FindAsync([id], cancellationToken);
        if (existing is null)
            return ServiceResult<bool>.Failure(ServiceError.NotFound);

        mapper.Map(category, existing);
        existing.CategoryName = existing.CategoryName.Trim();
        existing.Description = existing.Description?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> DeleteCategoryAsync(int id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FindAsync([id], cancellationToken);
        if (category is null)
            return ServiceResult<bool>.Failure(ServiceError.NotFound);
        if (await db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            return ServiceResult<bool>.Failure(ServiceError.Conflict, "Category cannot be deleted while products reference it.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken)
    {
        var products = await db.Products.AsNoTracking().Include(p => p.Category)
            .OrderBy(p => p.ProductName).ToListAsync(cancellationToken);
        return mapper.Map<List<ProductDto>>(products);
    }

    public async Task<ProductDto?> GetProductAsync(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductId == id, cancellationToken);
        return product is null ? null : mapper.Map<ProductDto>(product);
    }

    public async Task<ServiceResult<ProductDto>> CreateProductAsync(ProductSaveDto product, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(product.ProductName) || string.IsNullOrWhiteSpace(product.SKU))
            return ServiceResult<ProductDto>.Failure(ServiceError.Invalid, "Product name and SKU are required.");
        if (product.MinimumStockLevel < 0)
            return ServiceResult<ProductDto>.Failure(ServiceError.Invalid, "Minimum stock level cannot be negative.");
        if (!await db.Categories.AnyAsync(c => c.CategoryId == product.CategoryId && c.IsActive, cancellationToken))
            return ServiceResult<ProductDto>.Failure(ServiceError.Invalid, "Valid category is required.");

        var entity = mapper.Map<Product>(product);
        entity.ProductName = entity.ProductName.Trim();
        entity.SKU = entity.SKU.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Products.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        db.Stocks.Add(new Stock { ProductId = entity.ProductId, Quantity = 0 });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var savedProduct = await db.Products.AsNoTracking().Include(p => p.Category)
            .FirstAsync(p => p.ProductId == entity.ProductId, cancellationToken);
        return ServiceResult<ProductDto>.Success(mapper.Map<ProductDto>(savedProduct));
    }

    public async Task<ServiceResult<bool>> UpdateProductAsync(int id, ProductSaveDto product, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(product.ProductName) || string.IsNullOrWhiteSpace(product.SKU))
            return ServiceResult<bool>.Failure(ServiceError.Invalid, "Product name and SKU are required.");
        if (product.MinimumStockLevel < 0)
            return ServiceResult<bool>.Failure(ServiceError.Invalid, "Minimum stock level cannot be negative.");

        var existing = await db.Products.FindAsync([id], cancellationToken);
        if (existing is null)
            return ServiceResult<bool>.Failure(ServiceError.NotFound);
        if (!await db.Categories.AnyAsync(c => c.CategoryId == product.CategoryId && c.IsActive, cancellationToken))
            return ServiceResult<bool>.Failure(ServiceError.Invalid, "Valid category is required.");

        mapper.Map(product, existing);
        existing.ProductName = existing.ProductName.Trim();
        existing.SKU = existing.SKU.Trim();
        existing.Description = existing.Description?.Trim();
        existing.UnitOfMeasure = existing.UnitOfMeasure.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    public async Task<ServiceResult<bool>> DeleteSupplierAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.FindAsync([id], cancellationToken);
        if (supplier is null)
            return ServiceResult<bool>.Failure(ServiceError.NotFound);
        if (await db.GoodsReceipts.AnyAsync(r => r.SupplierId == id, cancellationToken))
            return ServiceResult<bool>.Failure(ServiceError.Conflict, "Supplier cannot be deleted while receipts reference it.");

        db.Suppliers.Remove(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken)
    {
        var suppliers = await db.Suppliers.AsNoTracking().Where(s => s.IsActive)
            .OrderBy(s => s.SupplierName).ToListAsync(cancellationToken);
        return mapper.Map<List<SupplierDto>>(suppliers);
    }

    public async Task<SupplierDto?> GetSupplierAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.SupplierId == id, cancellationToken);
        return supplier is null ? null : mapper.Map<SupplierDto>(supplier);
    }

    public async Task<ServiceResult<SupplierDto>> CreateSupplierAsync(SupplierSaveDto supplier, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplier.SupplierName))
            return ServiceResult<SupplierDto>.Failure(ServiceError.Invalid, "Supplier name is required.");

        var entity = mapper.Map<Supplier>(supplier);
        entity.SupplierName = entity.SupplierName.Trim();
        db.Suppliers.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<SupplierDto>.Success(mapper.Map<SupplierDto>(entity));
    }

    public async Task<ServiceResult<bool>> UpdateSupplierAsync(int id, SupplierSaveDto supplier, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(supplier.SupplierName))
            return ServiceResult<bool>.Failure(ServiceError.Invalid, "Supplier name is required.");

        var existing = await db.Suppliers.FindAsync([id], cancellationToken);
        if (existing is null)
            return ServiceResult<bool>.Failure(ServiceError.NotFound);

        mapper.Map(supplier, existing);
        existing.SupplierName = existing.SupplierName.Trim();
        existing.ContactPerson = existing.ContactPerson?.Trim();
        existing.Email = existing.Email?.Trim();
        existing.Phone = existing.Phone?.Trim();
        existing.Address = existing.Address?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return ServiceResult<bool>.Success(true);
    }
}
