namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class CommandMetaData
    {
        public string JobName { get; set; }
        public string MdmsTaskName { get; set; }
        public int Priority { get; set; } = 0;
        public int AllowedAttemptCount { get; set; }
        public Period ValidityPeriod { get; set; }
    }
}
