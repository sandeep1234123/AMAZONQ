using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Processes
{
    public class RepeatedTaskKeeper
    {
        public delegate void TaskAction(DateTime expectedRunTime, TaskArg args);

        private uint scheduleAheadBufferInMin = 0;
        private readonly ILogger logger;
        private ConcurrentDictionary<string, Timer> tasks = new ConcurrentDictionary<string, Timer>();

        public RepeatedTaskKeeper(uint bufferMins, CancellationToken stopSignal, ILogger logger)
        {
            scheduleAheadBufferInMin = bufferMins;
            this.logger = logger;

            stopSignal.Register(() => { this.StopAllTasks(); });
        }

        public void ScheduleTimelyTask(DateTime firstRunDateTime, uint intervalInMinutes,
            string taskIdentifier, TaskAction task,
            object state = null, DateTime? untilDateTime = null, bool considerBuffer = true)//, DateTime now)
        {
            uint buffer = considerBuffer ? scheduleAheadBufferInMin : 0;

            DateTime now = DateTime.Now;
            DateTime nextRun = DateTime.MaxValue;

            if (now < firstRunDateTime)
            {
                nextRun = firstRunDateTime;
            }
            else //when now >= firstRunDateTime
            {
                nextRun = new DateTime(now.Year, now.Month, now.Day,
                    firstRunDateTime.Hour, firstRunDateTime.Minute, 0);

                if (nextRun > now)
                {
                    do
                    {
                        nextRun = nextRun.AddMinutes(-intervalInMinutes);

                    } while (nextRun.AddMinutes(-buffer) > now);

                    nextRun = nextRun.AddMinutes(intervalInMinutes);
                }
                else if (nextRun <= now)
                {
                    DateTime scheduleTime = DateTime.MaxValue;
                    do
                    {
                        nextRun = nextRun.AddMinutes(intervalInMinutes);
                        scheduleTime = nextRun.AddMinutes(-buffer);

                    } while (scheduleTime <= now);
                }
            }

            TimeSpan timeToGo = nextRun - now;
            if (timeToGo <= TimeSpan.Zero)
            {
                timeToGo = TimeSpan.Zero;
            }

            TaskArg args = new TaskArg(taskIdentifier, firstRunDateTime, intervalInMinutes,
                state, untilDateTime);

            var timer = new Timer(x =>
            {
                try
                {
                    task(DateTime.Now.AddMinutes(buffer), args);

                    if (args.IntervalInMinutes == uint.MaxValue
                        || (args.UntilDateTime.HasValue
                            && DateTime.Now.AddMinutes(args.IntervalInMinutes) > args.UntilDateTime.Value)
                    )
                    {
                        if (tasks.ContainsKey(args.Identifier))
                        {
                            RemoveTask(args.Identifier);
                        }
                    }
                }
                catch (Exception ex)
                {
                    string errorMessage = $"Error Executing Task [id:{taskIdentifier}]";
                   // logger.LogError(ex, errorMessage, args);
                }

            }, null, timeToGo, TimeSpan.FromMinutes(intervalInMinutes));

            tasks[taskIdentifier] = timer;

            //logger.LogInformation($"Task Added: [id-{taskIdentifier}" +
            //    $"|Repeat interval: {intervalInMinutes} mins" +
            //    $"|First Run DateTime: {firstRunDateTime}" +
            //    $"|Next Run Datetime: {nextRun}" +
            //    $"|Until Datetime: {untilDateTime?.ToString()}]");
        }
        public void ScheduleWeeklyTask(DateTime firstRunDateTime, DayOfWeek dayOfWeek,
            string taskIdentifier, TaskAction task,
            object state = null, DateTime? untilDateTime = null, bool considerBuffer = true)
        {
            DateTime computedFirstRunDate = DateTime.MaxValue;
            if (firstRunDateTime.DayOfWeek == dayOfWeek)
            {
                computedFirstRunDate = firstRunDateTime;
            }
            else if (firstRunDateTime.DayOfWeek < dayOfWeek)
            {
                int delta = (int)dayOfWeek - (int)firstRunDateTime.DayOfWeek;
                computedFirstRunDate = firstRunDateTime.AddDays(delta);
            }
            else
            {
                int delta = 7 - ((int)firstRunDateTime.DayOfWeek - (int)dayOfWeek);
                computedFirstRunDate = firstRunDateTime.AddDays(delta);
            }

            ScheduleTimelyTask(computedFirstRunDate, 7 * 24 * 60, taskIdentifier, task, state,
                untilDateTime, considerBuffer);
        }

        public void ScheduleMonthlyTask(DateTime firstRunDateTime, int dayOftheMonth,
            string taskIdentifier, TaskAction task,
            object state = null, DateTime? untilDateTime = null, bool considerBuffer = true)
        {
            uint buffer = considerBuffer ? scheduleAheadBufferInMin : 0;

            DateTime now = DateTime.Now;
            DateTime nextRun = DateTime.MaxValue;

            if (now < firstRunDateTime)
            {
                nextRun = firstRunDateTime;
            }
            else //when now >= firstRunDateTime
            {
                nextRun = new DateTime(now.Year, now.Month, dayOftheMonth,
                    firstRunDateTime.Hour, firstRunDateTime.Minute, 0);

                while (nextRun <= now)
                {
                    nextRun = nextRun.AddMonths(1);
                }
            }

            TimeSpan timeToGo = nextRun - now;
            if (timeToGo <= TimeSpan.Zero)
            {
                timeToGo = TimeSpan.Zero;
            }

            TaskArg args = new TaskArg(taskIdentifier, firstRunDateTime, (uint)dayOftheMonth, state, untilDateTime);

            var timer = new Timer(x =>
            {
                try
                {
                    task(DateTime.Now.AddMinutes(buffer), args);

                    if (args.IntervalInMinutes == uint.MaxValue
                        || (args.UntilDateTime.HasValue
                            && DateTime.Now.AddMinutes(args.IntervalInMinutes) > args.UntilDateTime.Value))
                    {
                        if (tasks.ContainsKey(args.Identifier))
                        {
                            RemoveTask(args.Identifier);
                        }
                    }

                    DateTime thisNow = DateTime.Now;
                    DateTime potentialNextRun = new DateTime(thisNow.Year, thisNow.Month, dayOftheMonth,
                        firstRunDateTime.Hour, firstRunDateTime.Minute, 0).AddMonths(1);

                    tasks[args.Identifier].Change(potentialNextRun - thisNow, TimeSpan.FromDays(35));
                }
                catch (Exception ex)
                {
                    string errorMessage = $"Error Executing Task [id:{taskIdentifier}]";
                    logger.LogError(ex, errorMessage, args);
                }

            }, null, timeToGo, TimeSpan.FromDays(35));

            tasks[taskIdentifier] = timer;

            logger.LogInformation($"Task Added: [id-{taskIdentifier}" +
                $"|Repeat Day of the Month: {dayOftheMonth} " +
                $"|First Run DateTime: {firstRunDateTime}" +
                $"|Next Run Datetime: {nextRun}" +
                $"|Until Datetime: {untilDateTime?.ToString()}]");
        }
        public void RemoveTask(string taskID)
        {
            Timer taskToBeRemoved = null;
            if (tasks.ContainsKey(taskID))
            {
                tasks[taskID].Dispose();
                tasks.TryRemove(taskID, out taskToBeRemoved);
                //logger.LogDebug($"Task Removed: [id-{taskID}]");
            }
        }
        public void StopAllTasks()
        {
            if (tasks.Keys.Count > 0)
            {
                foreach (var task in tasks)
                {
                    task.Value.Dispose();
                }
            }
        }
    }
}
