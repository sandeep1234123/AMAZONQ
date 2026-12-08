using Genus.IoT.Essentials.DataStructures;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class IdentityManagement : Feature
    {
        internal IdentityManagement(Feature feature) : base(feature) { }
        public uint AttemptCount
        {
            get
            {
                return GetAttribute<uint>("AttemptCount", 3);
            }
            set
            {
                SetAttribute("AttemptCount", value);
            }
        }

        public uint AttemptCountPeriodInMin
        {
            get
            {
                return GetAttribute<uint>("AttemptCountPeriodInMin", 30);
            }
            set
            {
                SetAttribute("AttemptCountPeriodInMin", value);
            }
        }

        public uint MaxLockPeriodInMin
        {
            get
            {
                return GetAttribute<uint>("MaxLockPeriodInMin", 24*60);
            }
            set
            {
                SetAttribute("MaxLockPeriodInMin", value);
            }
        }

        public bool ClearLockAtDayEnd
        {
            get
            {
                return GetAttribute<bool>("ClearLockAtDayEnd", false);
            }
            set
            {
                SetAttribute("ClearLockAtDayEnd", value);
            }
        }
        public int PasswordTTL
        {
            get
            {
                return GetAttribute<int>("PasswordTTL", 180);
            }
            set
            {
                SetAttribute("PasswordTTL", value);
            }

        }
        public PasswordPolicy[] PasswordPolicy
        {
            get
            {
                return GetAttribute<PasswordPolicy[]>("PasswordPolicy", null);
            }
            set
            {
                SetAttribute("PasswordTTL", value);
            }

        }
    }
}
