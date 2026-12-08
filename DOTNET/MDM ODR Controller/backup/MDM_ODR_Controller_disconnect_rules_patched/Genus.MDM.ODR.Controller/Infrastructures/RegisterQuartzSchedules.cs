using System;
using Genus.MDM.RCDC.Scheduler.Configs;
using Genus.MDM.RCDC.Scheduler.Infrastructures.QuartzJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
namespace Genus.MDM.RCDC.Scheduler.Infrastructures
{
    public static class RegisterQuartzSchedules
    {
        public static void RegisterRcDcJobs(this IServiceCollection services, IConfiguration configuration)
        {
            // Add Quartz services
            var rcdcJobConfig = configuration.GetSection(nameof(ODRJobConfig)).Get<ODRJobConfig>();
            if (rcdcJobConfig == null)
            {
                Console.WriteLine($"rcdcJobConfig :: NOT APPLICABLE");
                return;
            }
            // Publish Jobs
            
            if(rcdcJobConfig.IsDisconnectJobActive)
                RegisterDisconnectJob(services, configuration, rcdcJobConfig);

            if (rcdcJobConfig.IsConnectJobActive)
                RegisterReconnectJob(services, configuration, rcdcJobConfig);

        }

        private static void RegisterReconnectJob(IServiceCollection services, IConfiguration configuration, ODRJobConfig jobConfig)
        {

            services.AddQuartz(q =>
            {
                var jobKey = new JobKey("RegisterReconnectJob");
                q.AddJob<ReconnectJob>(opts => opts.WithIdentity(jobKey));
                q.AddTrigger(opts => opts
                   .ForJob(jobKey)
                   .WithIdentity("RegisterReconnectJobTrigger")
                   .StartNow() // Start immediately;
                   .WithCronSchedule(jobConfig.ConnectJobCronExpression));
            });

            services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

            Console.WriteLine("Register Reconnect Job :: OK");

        }

      
        private static void RegisterDisconnectJob(IServiceCollection services, IConfiguration configuration, ODRJobConfig jobConfig)
        {
            

            services.AddQuartz(q =>
            {
                // Define a job trigger
                var jobKey = new JobKey("DisconnectJob");
                q.AddJob<DisconnectJob>(opts => opts.WithIdentity(jobKey));
                q.AddTrigger(opts => opts
                    .ForJob(jobKey)
                    .WithIdentity("DisconnectJobTrigger")
                    .StartNow()
                    .WithCronSchedule(jobConfig.DisconnectJobCronExpression));
            });

            services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

            Console.WriteLine($"Register::Disconnect :: Scheduled with cron '{jobConfig.DisconnectJobCronExpression}'");

        }
    }
}
