using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace WS_ImportWorker
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((hostingContext, config) =>
            {
                config.AddJsonFile("appsettings.WSImport.json", optional: true, reloadOnChange: true);
            })
                .ConfigureServices((hostContext, services) =>
                {
                    services.Configure<SysConfiguration>(hostContext.Configuration.GetSection("SysConfiguration"));
                    services.AddHostedService<Worker>();
                });
    }
}
