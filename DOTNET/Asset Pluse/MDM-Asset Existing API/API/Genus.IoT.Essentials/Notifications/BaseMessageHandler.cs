using System.Collections.Concurrent;
using System.Threading;
using System;
using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials.Notifications
{
    public abstract class BaseMessageHandler<TMessage>
       where TMessage : class
    {
        protected BaseMessageHandlerConfiguration HandlerConfig { get; }
        protected BlockingCollection<TMessage> Messages { get; set; }

        protected string handlingSubstage = null;
        protected string additionalInfo = null;

        protected BaseMessageHandler(IConfiguration sharedSettings, BaseMessageHandlerConfiguration handlerConfig = null)
        {
            this.HandlerConfig = handlerConfig;

            if (this.HandlerConfig is null)
            {
                this.HandlerConfig = new BaseMessageHandlerConfiguration(sharedSettings);
            }

            Initialize();
        }
        protected bool HandleMessage(TMessage message, int timeAllowedToProcessInMilliSecs, CancellationToken cancelSignal)
        {
            bool addResult = false;
            try
            {
                addResult = Messages.TryAdd(message, timeAllowedToProcessInMilliSecs, cancelSignal);
            }
            catch (OperationCanceledException ocException)
            {
                //Exception suppressed
            }

            if (!addResult)
            {
                //TODO - log that a message could be handled because of timeout
            }

            return addResult;
        }

        protected void ProcessMessage()
        {
            TMessage message = null;

            while (true)
            {
                if (Messages.TryTake(out message, HandlerConfig.TakeTimeoutInMilliSeconds))
                {
                    try
                    {
                        HandleMessage(message);
                    }
                    catch (Exception ex)
                    {
                        //TODO: Log
                    }
                }
            }
        }

        protected abstract void HandleMessage(TMessage message);

        protected virtual void Initialize()
        {
            Messages = new BlockingCollection<TMessage>(HandlerConfig.MessageQueueCapacity);

            for (int threadCounter = 0; threadCounter < HandlerConfig.WorkingThreadCount; threadCounter++)
            {
                Thread thread = new Thread(this.ProcessMessage);
                thread.Name = $"SmsWorkingThread{threadCounter + 1}"; //TODO - fix the thread name
                thread.Start();
            }
        }
    }
}
