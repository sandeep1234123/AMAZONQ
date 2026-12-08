using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SettingsController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetSettings()
        {
            var settings = new
            {
                theme = "mint-green",
                notifications = true,
                autoRefresh = true,
                language = "en",
                timezone = "UTC"
            };

            return Ok(settings);
        }

        [HttpPost]
        public IActionResult SaveSettings([FromBody] object settings)
        {
            // In a real application, you would save to database or user preferences
            return Ok(new { message = "Settings saved successfully", timestamp = DateTime.UtcNow });
        }
    }
}