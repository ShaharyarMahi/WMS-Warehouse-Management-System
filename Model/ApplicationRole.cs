
using Microsoft.AspNetCore.Identity;

namespace WMS_Warehouse_Management_System.Model
{
    public class ApplicationRole : IdentityRole
    {
        public string? Description { get; set; }
    }
}
