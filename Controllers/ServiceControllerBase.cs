using Microsoft.AspNetCore.Mvc;
using WMS_Warehouse_Management_System.Services;

namespace WMS_Warehouse_Management_System.Controllers;

public abstract class ServiceControllerBase : ControllerBase
{
    protected IActionResult ToActionResult<T>(ServiceResult<T> result)
        => result.Error switch
        {
            ServiceError.Invalid => BadRequest(result.Message),
            ServiceError.NotFound => NotFound(),
            ServiceError.Conflict => Conflict(result.Message),
            _ => throw new InvalidOperationException("A successful service result cannot be converted to an error response.")
        };
}
