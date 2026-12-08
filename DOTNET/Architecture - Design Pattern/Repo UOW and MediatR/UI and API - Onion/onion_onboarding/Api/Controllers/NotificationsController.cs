using Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public NotificationsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            var notifications = await _unitOfWork.Notifications.GetAllAsync();
            var result = notifications.OrderByDescending(n => n.CreatedAt).Select(n => new
            {
                id = n.Id,
                title = n.Title,
                message = n.Message,
                time = n.CreatedAt,
                read = n.IsRead
            });

            return Ok(result);
        }

        [HttpPost("{id}/mark-read")]
        public async Task<IActionResult> MarkAsRead(Guid id)
        {
            var notification = await _unitOfWork.Notifications.GetByIdAsync(id);
            if (notification == null)
                return NotFound();

            notification.IsRead = true;
            await _unitOfWork.CompleteAsync();

            return Ok(new { message = "Notification marked as read", id });
        }
    }
}