using Application.Queries;
using Application.Query;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MCOReportController : ControllerBase
    {
        private readonly IMediator _mediator;
        public MCOReportController(IMediator mediator) => _mediator = mediator;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] DateOnly fromDate,[FromQuery] DateOnly toDate)
        {
            var mcoReports = await _mediator.Send( new GetAllMCOReportQuery(fromDate, toDate));

            return Ok(mcoReports);
        }
    }
}
