using System.IO;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using System.Runtime.CompilerServices;
using System.Text;
using System;

namespace Genus.IoT.Essentials.Logging
{
    public delegate void LogError(Error error);
    public static class LoggingExtensions
    {
        public static LogError ReportError { get; set; }

        public static void SetContext(this ILogger Logger, string messageID, string deviceID, string packetName)
        {
            string spacer = "--";
            string ctx = $"{messageID}|{deviceID ?? spacer}|{packetName ?? spacer}";
            Logger.BeginScope<Dictionary<string, string>>(new Dictionary<string, string>() {
                {"ctx", ctx } });
        }

        public static void Information(this ILogger Logger, string message, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (Logger.IsEnabled(LogLevel.Debug))
            {
                Logger.LogTrace($"{message}" +
                    $"|Source: {Path.GetFileNameWithoutExtension(sourceFilePath)}-{memberName}-{sourceLineNumber}");
            }
        }
        public static void Debug(this ILogger Logger, string message, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0, params Variable[] variables)
        {
            if (Logger.IsEnabled(LogLevel.Debug))
            {
                string msgWithVariables = BuildLogMessage(variables, message);

                Logger.LogDebug($"{msgWithVariables}|Source: {Path.GetFileNameWithoutExtension(sourceFilePath)}-{memberName}-{sourceLineNumber}");
            }
        }
        public static void Trace(this ILogger Logger, string message, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0, params Variable[] variables)
        {
            if (Logger.IsEnabled(LogLevel.Trace))
            {
                string msgWithVariables = BuildLogMessage(variables, message);

                Logger.LogTrace($"{msgWithVariables}|Source: {Path.GetFileNameWithoutExtension(sourceFilePath)}-{memberName}-{sourceLineNumber}");
            }
        }

        public static void Error(this ILogger Logger, Error error, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            error.ReportingServer = System.Environment.MachineName;
            error.ReportingProcessPhy = System.Diagnostics.Process.GetCurrentProcess().ProcessName;

            StringBuilder errorMsg = new StringBuilder();
            errorMsg.AppendLine($"----------------------------- E R R O R -----------------------------");
            errorMsg.AppendLine($"MessageID: {error.MessageID}, DeviceID: {error.DeviceID}");
            errorMsg.AppendLine($"ReportingTime: {error.ReportingTime}");
            errorMsg.AppendLine($"ReportingServer: {error.ReportingServer}");
            errorMsg.AppendLine($"ReportingProcessPhy: {error.ReportingProcessPhy}");
            errorMsg.AppendLine($"ReportingProcessLogical: {error.ReportingProcessLogical}");
            errorMsg.AppendLine($"ReportingStage: {error.ProcessingStage}");
            errorMsg.AppendLine($"ReportingSubstage: {error.ProcessingSubStage}");
            errorMsg.AppendLine($"ErrorMsg: {error.InterpretedErrorMessage}");
            errorMsg.AppendLine($"AdditionalInfo: {error.AdditionalInfo}");

            errorMsg.AppendLine($"MessageType: {error.MessageType}");
            errorMsg.AppendLine($"IsPull: {error.IsPull}");

            Logger.LogError(error.Exception, errorMsg.ToString());
            if (ReportError is not null)
            {
                ReportError(error);
            }
        }

        public static void TraceMethodInvoke(this ILogger Logger, Dictionary<string, object> parameters = null, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (Logger.IsEnabled(LogLevel.Trace))
            {
                Trace(Logger, "Method Invoke", sourceFilePath, memberName, sourceLineNumber);
            }
        }

        public static void TraceMethodExit(this ILogger Logger, object returnValue = null, [CallerFilePath] string sourceFilePath = "",
            [CallerMemberName] string memberName = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            if (Logger.IsEnabled(LogLevel.Trace))
            {
                Trace(Logger, "Method Exit", sourceFilePath, memberName, sourceLineNumber);
            }
        }
        private static string BuildLogMessage(Variable[] variables, string originalMessage)
        {
            string msgWithVariables = originalMessage;

            if (variables?.Length > 0)
            {
                StringBuilder variablesText = new StringBuilder();
                for (int indexer = 0; indexer < variables.Length; indexer++)
                {
                    Variable variable = variables[indexer];
                    string value = null;
                    if (variable.Value is byte[])
                    {
                        value = BitConverter.ToString(variable.Value as byte[]);
                    }
                    else
                    {
                        value = variable.Value?.ToString();
                    }

                    variablesText.AppendLine($"\t{indexer+1}. name: {variable.Name}, value: {variable.Value}");
                }

                msgWithVariables += System.Environment.NewLine + variablesText.ToString();
            }

            return msgWithVariables;
        }

        public static void LogProcessStart(this ILogger Logger, Error error)
        {
        }

        public static void LogProcessStop(this ILogger Logger, Error error)
        {
        }
    }
}
