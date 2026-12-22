using AutoMapper;
using WMS_Warehouse_Management_System.DTOs;
using WMS_Warehouse_Management_System.Model;

namespace WMS_Warehouse_Management_System.Mapper;

public sealed class WmsMappingProfile : Profile
{
    public WmsMappingProfile()
    {
        CreateMap<Category, CategoryDto>();
        CreateMap<CategorySaveDto, Category>()
            .ForMember(destination => destination.CategoryId, options => options.Ignore())
            .ForMember(destination => destination.Products, options => options.Ignore());

        CreateMap<Product, ProductDto>()
            .ForMember(destination => destination.CategoryName, options => options.MapFrom(source => source.Category.CategoryName));
        CreateMap<ProductSaveDto, Product>()
            .ForMember(destination => destination.ProductId, options => options.Ignore())
            .ForMember(destination => destination.Category, options => options.Ignore());

        CreateMap<Supplier, SupplierDto>();
        CreateMap<SupplierSaveDto, Supplier>()
            .ForMember(destination => destination.SupplierId, options => options.Ignore());

        CreateMap<GoodsReceiptItemCreateDto, GoodsReceiptItem>()
            .ForMember(destination => destination.ReceiptItemId, options => options.Ignore())
            .ForMember(destination => destination.ReceiptId, options => options.Ignore())
            .ForMember(destination => destination.GoodsReceipt, options => options.Ignore())
            .ForMember(destination => destination.Product, options => options.Ignore());
        CreateMap<GoodsReceiptCreateDto, GoodsReceipt>()
            .ForMember(destination => destination.ReceiptId, options => options.Ignore())
            .ForMember(destination => destination.ReceivedByUserId, options => options.Ignore())
            .ForMember(destination => destination.ApprovedByUserId, options => options.Ignore())
            .ForMember(destination => destination.Status, options => options.Ignore())
            .ForMember(destination => destination.RejectionReason, options => options.Ignore())
            .ForMember(destination => destination.ApprovedAt, options => options.Ignore())
            .ForMember(destination => destination.ReceiptDate, options => options.Ignore())
            .ForMember(destination => destination.Supplier, options => options.Ignore());
        CreateMap<GoodsReceiptItem, GoodsReceiptItemDto>()
            .ForMember(destination => destination.ProductName, options => options.MapFrom(source => source.Product.ProductName));
        CreateMap<GoodsReceipt, GoodsReceiptDto>()
            .ForMember(destination => destination.SupplierName, options => options.MapFrom(source => source.Supplier.SupplierName));

        CreateMap<GoodsDispatchItemCreateDto, GoodsDispatchItem>()
            .ForMember(destination => destination.DispatchItemId, options => options.Ignore())
            .ForMember(destination => destination.DispatchId, options => options.Ignore())
            .ForMember(destination => destination.GoodsDispatch, options => options.Ignore())
            .ForMember(destination => destination.Product, options => options.Ignore());
        CreateMap<GoodsDispatchCreateDto, GoodsDispatch>()
            .ForMember(destination => destination.DispatchId, options => options.Ignore())
            .ForMember(destination => destination.DispatchedByUserId, options => options.Ignore())
            .ForMember(destination => destination.ApprovedByUserId, options => options.Ignore())
            .ForMember(destination => destination.Status, options => options.Ignore())
            .ForMember(destination => destination.RejectionReason, options => options.Ignore())
            .ForMember(destination => destination.ApprovedAt, options => options.Ignore())
            .ForMember(destination => destination.DispatchDate, options => options.Ignore());
        CreateMap<GoodsDispatchItem, GoodsDispatchItemDto>()
            .ForMember(destination => destination.ProductName, options => options.MapFrom(source => source.Product.ProductName));
        CreateMap<GoodsDispatch, GoodsDispatchDto>();

        CreateMap<Stock, StockDto>()
            .ForMember(destination => destination.ProductName, options => options.MapFrom(source => source.Product.ProductName))
            .ForMember(destination => destination.SKU, options => options.MapFrom(source => source.Product.SKU));
        CreateMap<StockMovement, StockMovementDto>()
            .ForMember(destination => destination.ProductName, options => options.MapFrom(source => source.Product.ProductName));

        CreateMap<ApplicationUser, UserDto>()
            .ForMember(destination => destination.Roles, options => options.Ignore());
        CreateMap<CreateUserDto, ApplicationUser>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.UserName, options => options.MapFrom(source => source.Email.Trim()))
            .ForMember(destination => destination.Email, options => options.MapFrom(source => source.Email.Trim()))
            .ForMember(destination => destination.FullName, options => options.MapFrom(source => source.FullName.Trim()))
            .ForMember(destination => destination.EmployeeCode, options => options.MapFrom(source => source.EmployeeCode.Trim()))
            .ForMember(destination => destination.IsActive, options => options.MapFrom(_ => true))
            .ForMember(destination => destination.MustChangePassword, options => options.MapFrom(_ => true))
            .ForMember(destination => destination.NormalizedUserName, options => options.Ignore())
            .ForMember(destination => destination.NormalizedEmail, options => options.Ignore())
            .ForMember(destination => destination.EmailConfirmed, options => options.Ignore())
            .ForMember(destination => destination.PasswordHash, options => options.Ignore())
            .ForMember(destination => destination.SecurityStamp, options => options.Ignore())
            .ForMember(destination => destination.ConcurrencyStamp, options => options.Ignore())
            .ForMember(destination => destination.PhoneNumber, options => options.Ignore())
            .ForMember(destination => destination.PhoneNumberConfirmed, options => options.Ignore())
            .ForMember(destination => destination.TwoFactorEnabled, options => options.Ignore())
            .ForMember(destination => destination.LockoutEnd, options => options.Ignore())
            .ForMember(destination => destination.LockoutEnabled, options => options.Ignore())
            .ForMember(destination => destination.AccessFailedCount, options => options.Ignore());
        CreateMap<ApplicationUser, CreatedUserDto>()
            .ForMember(destination => destination.Role, options => options.Ignore());
    }
}
