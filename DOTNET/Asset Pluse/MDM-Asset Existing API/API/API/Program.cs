using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
            CreateWebHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)

            .ConfigureLogging((hostingContext, logging) =>
            {
                logging.AddConfiguration(hostingContext.Configuration.GetSection("Logging")); //appsettings.json
                logging.AddConsole(); //Adds a console logger named 'Console' to the factory.
                logging.AddDebug(); //Adds a debug logger named 'Debug' to the factory.
                logging.AddEventSourceLogger(); //Adds an event logger named 'EventSource' to the factory.
                                                // Enable NLog as one of the Logging Provider
                logging.AddNLog();
                logging.Services.AddDistributedMemoryCache();
                logging.Services.AddSession();
            })
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });

        public static IWebHostBuilder CreateWebHostBuilder(string[] args) =>
           WebHost.CreateDefaultBuilder(args)
             .UseKestrel(options => {
                 //no effect...  I can only small files uploaded
                 options.Limits.MaxRequestBodySize = 1024 * 1024 * 1024;
                 //options.Limits.MaxRequestBodySize = long.MaxValue;

             })
               .ConfigureKestrel(serverOptions =>
               {
                   serverOptions.Limits.MaxRequestBodySize = long.MaxValue;

               });
    }
}
