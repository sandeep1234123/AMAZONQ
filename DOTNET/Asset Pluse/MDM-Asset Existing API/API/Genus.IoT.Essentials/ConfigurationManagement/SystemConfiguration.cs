using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class SystemConfiguration : ApplicationConfiguration//, ISystemConfiguration
    {
        private class SysFeature
        {
            public const string Estimation = "Estimation";
            public const string Prepayment = "Prepayment";
            public const string DataSLA = "DataSLA";
            public const string UILicence = "UILicence";
            public const string IdentityManagement = "IdentityManagement";
            public const string Commands = "Commands";
            public const string Misc = "Misc";
        }
        public Dictionary<string, Feature> Features { get; set; }

        private ConcurrentDictionary<string, Feature> featureImpls = 
            new ConcurrentDictionary<string, Feature>();
        public Estimation Estimation
        {
            get
            {
                Feature estimation = null;
                if(!featureImpls.TryGetValue(SysFeature.Estimation, out estimation))
                {
                    estimation = new Estimation(Features[SysFeature.Estimation]);
                    featureImpls.TryAdd(SysFeature.Estimation, estimation);
                }

                return estimation as Estimation;
            }
        }
        public Prepayment Prepayment
        {
            get
            {
                Feature prepayment = null;
                if (!featureImpls.TryGetValue(SysFeature.Prepayment, out prepayment))
                {
                    prepayment = new Prepayment(Features[SysFeature.Prepayment]);
                    featureImpls.TryAdd(SysFeature.Prepayment, prepayment);
                }

                return prepayment as Prepayment;
            }
        }
        public DataSLA DataSLA
        {
            get
            {
                Feature dataSLA = null;
                if (!featureImpls.TryGetValue(SysFeature.DataSLA, out dataSLA))
                {
                    dataSLA = new DataSLA(Features[SysFeature.DataSLA]);
                    featureImpls.TryAdd(SysFeature.DataSLA, dataSLA);
                }

                return dataSLA as DataSLA;
            }
        }

        public UILicence UILicence
        {
            get
            {
                Feature uiLicense = null;
                if (!featureImpls.TryGetValue(SysFeature.UILicence, out uiLicense))
                {
                    uiLicense = new UILicence(Features[SysFeature.UILicence]);
                    featureImpls.TryAdd(SysFeature.UILicence, uiLicense);
                }

                return uiLicense as UILicence;
            }
        }

        public IdentityManagement IdentityManagement
        {
            get
            {
                Feature identityManagement = null;
                if (!featureImpls.TryGetValue(SysFeature.IdentityManagement, out identityManagement))
                {
                    identityManagement = new IdentityManagement(Features[SysFeature.IdentityManagement]);
                    featureImpls.TryAdd(SysFeature.IdentityManagement, identityManagement);
                }

                return identityManagement as IdentityManagement;
            }
        }

        public Commands Commands
        {
            get
            {
                Feature commands = null;
                if (!featureImpls.TryGetValue(SysFeature.Commands, out commands))
                {
                    commands = new Commands(Features[SysFeature.Commands]);
                    featureImpls.TryAdd(SysFeature.Commands, commands);
                }

                return commands as Commands;
            }
        }

        public Misc Misc
        {
            get
            {
                Feature misc = null;
                if (!featureImpls.TryGetValue(SysFeature.Misc, out misc))
                {
                    misc = new Misc(Features[SysFeature.Misc]);
                    featureImpls.TryAdd(SysFeature.Misc, misc);
                }

                return misc as Misc;
            }
        }

        public string SPMBaseUrl { get; set; }
    }
}


