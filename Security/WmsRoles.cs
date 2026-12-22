namespace WMS_Warehouse_Management_System.Security;

public static class WmsRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string ReceivingOfficer = "Receiving Officer";
    public const string DispatchOfficer = "Dispatch Officer";

    public static readonly string[] All =
    [
        Admin,
        Manager,
        ReceivingOfficer,
        DispatchOfficer
    ];
}
