using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InternalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Dashboard data (HIRO 2026-12-26: every user sees the dashboard): open to any AUTHENTICATED
    // user - the iteration-3 dashboard-claim gate is relaxed to plain [Authorize] because a
    // restricted user without the dashboard row must still see the system card. Anonymous stays out.
    [Authorize]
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
