using Microsoft.Extensions.DependencyInjection;
using WS_NotificationService.Interfaces;
using WS_NotificationService.Repository;
using WS_NotificationService.Services;

namespace WS_NotificationService
{
    public class DependencyRegistration
    {
        public void Register(IServiceCollection container)
        {
            container.AddScoped<INotificationPublisher, NotificationPublisher>();
            container.AddScoped<INotificationRepository, NotificationRepository>();
            container.AddScoped<INotificationSubscriber, NotificationSubscriber>();
        }
    }
}