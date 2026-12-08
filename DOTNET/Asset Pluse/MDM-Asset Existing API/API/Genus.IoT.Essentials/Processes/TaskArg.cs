using System;

namespace Genus.IoT.Essentials.Processes
{
    public class TaskArg
    {
        public string Identifier { get; }
        public DateTime FirstRunDateTime { get; }
        public uint IntervalInMinutes { get; }
        public Object InitialState { get; }
        public DateTime? UntilDateTime { get; }

        public TaskArg(string identifier, DateTime firstRunDateTime, uint intervalInMinutes,
            Object initialState, DateTime? untilDateTime)
        {
            this.Identifier = identifier;
            this.FirstRunDateTime = firstRunDateTime;
            this.IntervalInMinutes = intervalInMinutes;
            this.InitialState = initialState;
            this.UntilDateTime = untilDateTime;
        }
    }
}
