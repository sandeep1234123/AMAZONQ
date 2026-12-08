using System;

namespace Genus.IoT.Essentials.Processes
{
    public class ProcessState
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public DateTime? LastRunTime { get; set; }
        public DateTime? CompletionDateTime { get; set; }
        public RunStatus LastRunStatus { get; set; }
        public int? ExecutionTimeInSeconds { get; set; }
        public DateTime? NextRunTime { get; set; }

        public bool? IsActive { get; set; }
        public string InputData { get; set; }

        public override string ToString()
        {
            return $"{{" +
                $"\"ID\": \"{ID}\"" +
                $",\"Name\": \"{Name}\"" +
                $",\"LastRunTime\": \"{LastRunTime}\"" +
                $",\"CompletionDateTime\": \"{CompletionDateTime}\"" +
                $",\"LastRunStatus\": \"{LastRunStatus}\"" +
                $",\"ExecutionTimeInSeconds\": \"{ExecutionTimeInSeconds}\"" +
                $",\"NextRunTime\": \"{NextRunTime}\"" +
                $",\"IsActive\": \"{IsActive}\"" +
                $",\"InputData\": {InputData}" +
                $"}}";
        }
    }
}
