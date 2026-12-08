using BusinessIntelligence.Configuration;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider.Data.Assets
{
    public class KCClass
    {
        private readonly KCAuthDetails KCSettings;

        public KCClass(IOptions<KCAuthDetails> mySettings)
        {
            KCSettings = mySettings.Value;
        }

        public void GetMethod()
        {
            string KCAuthority = KCSettings.Authority;
            string KCAudience = KCSettings.Audience;
        }
    }
}
