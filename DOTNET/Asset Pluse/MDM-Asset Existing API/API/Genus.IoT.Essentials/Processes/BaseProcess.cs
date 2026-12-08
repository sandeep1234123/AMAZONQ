using System;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Threading;

using Genus.IoT.Essentials.Logging;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Processes
{
    public abstract class BaseProcess
    {
        protected abstract int SystemProcessID { get; }
        protected virtual int OverRunProtection
        {
            get
            {
                return 5;
            }
        }

        protected virtual string LogicalProcessName
        {
            get { return this.name; }
        }
        protected IProcessStateManager ProcessStateManager { get; }
        protected RepeatedTaskKeeper RepeatedTaskKeeper { get; }
        protected DateTime CurrentExecutionTime { get; private set; }
        protected ILogger Logger { get; }
        protected string name;
        protected uint runEveryXMinutes;
        protected DateTime startDateTime = DateTime.Now.AddMinutes(1);
        protected DateTime? endDateTime;
        protected CancellationToken stoppingToken;

        protected string processingSubstage;
        protected string additionalInfoForException;

        object processLock = null;
        protected BaseProcess(IProcessStateManager processStateManager,
            RepeatedTaskKeeper repeatedTaskKeeper, ILogger logger)
        {
            Logger = logger;
            ProcessStateManager = processStateManager;
            RepeatedTaskKeeper = repeatedTaskKeeper;

            processLock = new object();
        }

        public virtual void Initialize(CancellationToken stoppingToken)
        {
            this.stoppingToken = stoppingToken;
            stoppingToken.Register(() => this.Stop());

            ProcessSettings settings = this.ProcessStateManager.GetProcessSettings(this.SystemProcessID.ToString());

            name = settings.Name;
            startDateTime = settings.StartDateTime.Value;
            runEveryXMinutes = settings.RunEveryXMinutes;
            endDateTime = settings.EndDateTime.HasValue ? settings.EndDateTime.Value : null;

            this.Logger.LogInformation($"Process '{this.LogicalProcessName}' with System Process ID: {SystemProcessID} initialized;" +
               $" StartDateTime: {startDateTime}, EndDatetime: {endDateTime}, RunEveryXMin: {runEveryXMinutes}.");

            //DoWork(DateTime.Now, null);
            RepeatedTaskKeeper.ScheduleTimelyTask(settings.StartDateTime.Value, settings.RunEveryXMinutes,
               $"SystemExtract_{this.SystemProcessID}", this.DoWork, null, settings.EndDateTime, false);

            this.Logger.LogInformation($"For Process '{this.LogicalProcessName}', Repeated Task scheduled for every {runEveryXMinutes} mins.");
        }

        protected virtual void DoWork(DateTime expectedRunTime, TaskArg args)
        {
            lock (processLock)
            {
                try
                {
                    CurrentExecutionTime = DateTime.Now;

                    Logger.SetContext(CurrentExecutionTime.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
                        this.LogicalProcessName, this.SystemProcessID.ToString());

                    processingSubstage = "Get-Process-State";
                    ProcessState processState = ProcessStateManager.GetProcessState(this.SystemProcessID.ToString());

                    Logger.Debug("Process state fetched", variables: new Variable[] { new Variable("processState", processState) });

                    bool isIterationSuccessful = true;
                    RunStatus thisRunStatus = RunStatus.None;
                    ProcessData processInputData = null;
                    ProcessData processUpdatedInputData = null;

                    processingSubstage = "Deserialize-Process-State";
                    additionalInfoForException = processState.InputData;
                    processInputData = processUpdatedInputData = GetProcessData(processState.InputData);
                    Logger.Debug("Deserialized Input Data", variables: new Variable[] { new Variable("processInputData", processInputData) });

                    DateTime? completionDateTime = null;
                    int? executionSpan = null;


                    if (processState.IsActive.HasValue && processState.IsActive.Value)
                    {
                        try
                        {
                            Stopwatch executionPerformanceWatch = new Stopwatch();
                            executionPerformanceWatch.Start();

                            processingSubstage = "Starting-Core-Execution";
                            processUpdatedInputData = Execute(stoppingToken, processInputData,
                                CurrentExecutionTime.AddMinutes(runEveryXMinutes - OverRunProtection));
                            executionPerformanceWatch.Stop();
                            completionDateTime = DateTime.Now;
                            executionSpan = (int)executionPerformanceWatch.ElapsedMilliseconds / 1000;
                            processingSubstage = "Completing-Core-Execution";
                        }
                        catch (Exception exception)
                        {
                            isIterationSuccessful = false;

                            Error error = new Error()
                            {
                                ProcessingStage = ProcessingStage.Processing,
                                ProcessingSubStage = processingSubstage,
                                InterpretedErrorMessage = $"Error Executing {LogicalProcessName}",
                                AdditionalInfo = additionalInfoForException,
                                Exception = exception
                            };

                            Logger.Error(error);
                        }
                        finally
                        {
                            thisRunStatus = isIterationSuccessful ? RunStatus.Success : RunStatus.Failed;
                        }
                    }
                    else
                    {
                        thisRunStatus = RunStatus.Disabled;
                    }

                    this.Logger.LogInformation($"Run completed with status {thisRunStatus}, executionSpan: {executionSpan} sec.");

                    processingSubstage = "Building-New-Process-State";
                    ProcessState updatedProcessState = new ProcessState()
                    {
                        ID = processState.ID,
                        Name = processState.Name,
                        LastRunTime = this.CurrentExecutionTime,
                        CompletionDateTime = completionDateTime,
                        ExecutionTimeInSeconds = executionSpan,
                        LastRunStatus = thisRunStatus,
                        InputData = SerializeJobData(processUpdatedInputData),
                        NextRunTime = expectedRunTime.AddMinutes(runEveryXMinutes)
                    };

                    processingSubstage = "Updating-Process-State";
                    Logger.Debug("Updating Process State", variables: new Variable[] { new Variable("updatedProcessState", updatedProcessState) });
                    ProcessStateManager.UpdateProcessState(updatedProcessState);
                    Logger.Debug("Process State Updated");
                    this.Logger.LogInformation($"Latest Process State: {updatedProcessState}");

                }
                catch (Exception exception)
                {
                    Error error = new Error()
                    {
                        ProcessingStage = ProcessingStage.Processing,
                        ProcessingSubStage = processingSubstage,
                        InterpretedErrorMessage = $"Error in {LogicalProcessName} run",
                        AdditionalInfo = additionalInfoForException,
                        Exception = exception
                    };

                    Logger.Error(error);
                }
            }
        }

        protected abstract ProcessData Execute(CancellationToken stoppingToken, ProcessData jobData, DateTime tryStoppingBy);
        protected virtual ProcessData GetProcessData(string serializedProcessInputData)
        {
            ProcessData lastExecutionJobData = null;
            if (!String.IsNullOrEmpty(serializedProcessInputData))
            {
                lastExecutionJobData = (ProcessData)JsonSerializer.Deserialize(serializedProcessInputData, GetProcessDataType());
            }

            return lastExecutionJobData;
        }
        protected string SerializeJobData(ProcessData processData)
        {
            string serializedJobData = null;

            if (processData != null)
            {
                serializedJobData = JsonSerializer.Serialize(processData, GetProcessDataType());
            }

            return serializedJobData;
        }
        protected virtual Type GetProcessDataType()
        {
            return typeof(ProcessData);
        }
        protected virtual void Stop()
        {
            RepeatedTaskKeeper.RemoveTask($"SystemExtract_{this.SystemProcessID}");

            this.Logger.LogInformation($"Process {this.LogicalProcessName} (ProcessID:{this.SystemProcessID}) stopped.");
        }
    }
}