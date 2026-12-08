using BusinessIntelligence.MyProvider;
using BusinessIntelligence.MyProvider.Data.Assets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using System;

namespace API.Extension
{
    public static class SchedulerExtensions
    {
        public static IServiceCollection AddSchedulerQuartz(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<SchedulerApiUrl>(
                configuration.GetSection("SchedulingApi"));

            services.AddHttpClient();

            services.AddQuartz(q =>
            {
                var jobKey =
         new JobKey("SchedulerJob");

                q.AddJob<SchedulerJob>(opts =>
                    opts.WithIdentity(jobKey));

                // RUN IMMEDIATELY ON APPLICATION START
                q.AddTrigger(opts => opts
                    .ForJob(jobKey)
                    .WithIdentity("SchedulerJob-Immediate")
                    .StartNow());

                // RUN DAILY AT 18:00
                q.AddTrigger(opts => opts
                    .ForJob(jobKey)
                    .WithIdentity("SchedulerJob-Daily")
                    .WithCronSchedule("0 0 18 * * ?"));
            });

            services.AddQuartzHostedService(q =>
            {
                q.WaitForJobsToComplete = true;
            });

            return services;
        }
    }
}