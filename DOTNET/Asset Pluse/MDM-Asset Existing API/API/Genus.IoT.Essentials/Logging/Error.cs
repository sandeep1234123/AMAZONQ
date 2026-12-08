using System;

namespace Genus.IoT.Essentials.Logging
{
    public class Error
    {
        public DateTime ReportingTime = DateTime.Now;
        public string MessageID;
        public string DeviceID;
        public string MessageType;
        public bool? IsPull;
        public string ReportingServer = IMeMyself.ServerName;
        public string ReportingProcessPhy = IMeMyself.PhysicalProcess;
        public string ReportingProcessLogical;
        public string ProcessingStage;
        public string ProcessingSubStage;
        public string InterpretedErrorMessage;
        public string AdditionalInfo;
        
        public Exception Exception;
        //public string OriginalErrorMessage;
        //public string StackTrace;
        public string Suggestion;
    }

    public class ProcessingStage
    {
        public const string AppInitialization = "AppInitialization";
        public const string Receiving = "Receiving";
        public const string Handling = "Handling";
        public const string Processing = "Processing";
    }
}
