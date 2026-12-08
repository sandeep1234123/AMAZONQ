namespace Genus.IoT.Essentials.DataStructures
{
    public class DeviceSelection
    {
        public string[] DeviceIDs { get; set; }
        public Range<string> DevicesRange { get; set; }
        public string HierarchyID { get; set; }
        public int? ScheduleID { get; set; }
    }
}
