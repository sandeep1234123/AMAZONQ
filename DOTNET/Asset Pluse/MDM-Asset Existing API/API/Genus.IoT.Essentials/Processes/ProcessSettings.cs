using System;

namespace Genus.IoT.Essentials.Processes
{
    public class ProcessSettings
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public uint RunEveryXMinutes { get; set; }      
        public DateTime? StartDateTime { get; set; }
        public DateTime? EndDateTime { get; set; }
        public override string ToString()
        {
            return $"{{" +
                $"\"ID\": \"{ID}\"" +
                $",\"Name\": \"{Name}\"" +
                $",\"RunEveryXMinutes\": \"{RunEveryXMinutes}\"" +
                $",\"StartDateTime\": \"{StartDateTime}\"" +
                $",\"EndDateTime\": \"{EndDateTime}\"" +
                $"}}";
        }
    }
}
