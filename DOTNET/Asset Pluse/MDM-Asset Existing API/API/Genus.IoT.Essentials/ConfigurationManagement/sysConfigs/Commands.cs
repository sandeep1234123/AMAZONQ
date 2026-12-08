using System.Collections.Concurrent;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Commands: Feature
    {
        ConcurrentDictionary<string, CommandMetaData> map;
        internal Commands(Feature feature) : base(feature) 
        {
            map = new ConcurrentDictionary<string, CommandMetaData>();

            CommandMetaData[] commandPriorities = base.GetAttribute<CommandMetaData[]>("Commands", null);
            Initialize(commandPriorities);
        }

        public CommandMetaData GetCommandDetails(string mdmsTaskName, string jobName)
        {
            CommandMetaData command = null;
            string key = BuildKey(mdmsTaskName, jobName);

            if(!map.TryGetValue(key, out command))
            {
                command = new CommandMetaData()
                {
                    JobName = jobName,
                    MdmsTaskName = mdmsTaskName,
                    Priority = 0,
                    AllowedAttemptCount = 3,
                    ValidityPeriod = new Period(1, 0, 0, 0)
                };
            }

            return command;
        }

        private void Initialize(CommandMetaData[] commands)
        {
            if (!(commands is null))
            {
                foreach (CommandMetaData command in commands)
                {
                    string key = BuildKey(command.MdmsTaskName, command.JobName);
                    map.TryAdd(key, command);
                }
            }
        }
        private string BuildKey(string mdmsTaskName, string jobName)
        {
            string part1 = string.IsNullOrEmpty(mdmsTaskName) ? "$" : mdmsTaskName.Trim();
            string part2 = string.IsNullOrEmpty(jobName) ? "$" : jobName.Trim();

            return $"{part1}_{part2}";
        }
    }
}
