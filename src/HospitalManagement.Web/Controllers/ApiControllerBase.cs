using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Web.Controllers
{
    /// <summary>
    /// Base controller for all API controllers
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public abstract class ApiControllerBase : ControllerBase
    {
    }
}