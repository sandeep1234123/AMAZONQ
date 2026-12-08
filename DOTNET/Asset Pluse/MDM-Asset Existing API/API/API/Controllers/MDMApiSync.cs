using BusinessIntelligence.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.DTOs.Request;
using System.Data;
using System.Threading.Tasks;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MDMApiSync : ControllerBase
    {
        private readonly IMDMSyncServices _syncService;

        public MDMApiSync(IMDMSyncServices syncService)
        {
            _syncService = syncService;
        }

        [HttpPost("Add")]
        public async Task<IActionResult> PostMeterAddRequestAsync([FromBody] MeterRequest request)
        {
            bool result = await _syncService.ProcessMeterAddDataAsync(request.MeterId);
            if (result)
            {
                return Ok(new { MeterId = request.MeterId, Message = "Success" });
            }
            else
            {
                return StatusCode(500, new { MeterId = request.MeterId, Message = "Failed to process" });
            }
        }

        [HttpPost("Update")]
        public async Task<IActionResult> PostMeterUpdateRequestAsync([FromBody] MeterRequest request)
        {
            bool result = await _syncService.ProcessMeterUpdateDataAsync(request.MeterId);
            if (result)
            {
                return Ok(new { MeterId = request.MeterId, Message = "Success" });
            }
            else
            {
                return StatusCode(500, new { MeterId = request.MeterId, Message = "Failed to process" });
            }
        }
        [HttpPost("Replace")]
        public async Task<IActionResult> PostMeterReplaceRequestAsync([FromBody] MeterRequest request)
        {

            bool result = await _syncService.ProcessMeterRepalceDataAsync(request.MeterId);

            if (result)
            {
                return Ok(new { MeterId = request.MeterId, Message = "Success" });
            }
            else
            {
                return StatusCode(500, new { MeterId = request.MeterId, Message = "Failed to process" });
            }
        }

        [HttpPost("Remove")]
        public async Task<IActionResult> PostMeterRemoveRequestAsync([FromBody] MeterRequest request)
        {

            bool result = await _syncService.ProcessMeterRemoveDataAsync(request.MeterId);

            if (result)
            {
                return Ok(new { MeterId = request.MeterId, Message = "Success" });
            }
            else
            {
                return StatusCode(500, new { MeterId = request.MeterId, Message = "Failed to process" });
            }
        }
    }
}
