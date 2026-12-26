using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InternalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Iteration 3: this endpoint previously had NO [Authorize] at all - system CPU/RAM/disk was
    // readable by an anonymous network request. The card lives on the Dashboard, so it now
    // needs the dashboard view permission (every signed-in page user has it; anonymous is out).
    [RequirePermission(PermissionKeys.Dashboard)]
    public class MetricsController : ControllerBase
    {
        private readonly SystemMetricsService _metrics;

        public MetricsController(SystemMetricsService metrics)
        {
            _metrics = metrics;
        }

        [HttpGet]
        public IActionResult Get() => Ok(_metrics.Sample());
    }
}
