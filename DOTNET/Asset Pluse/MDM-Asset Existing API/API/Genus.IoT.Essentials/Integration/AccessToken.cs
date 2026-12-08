using System;

namespace Genus.IoT.Essentials.Integration
{
    public class AccessToken
    {
        public string Token
        {
            get
            {
                return value;
            }
        }

        public DateTime Expiration;

        public bool HasNotExpired
        {
            get
            {
                return DateTime.Now.AddSeconds(-15) < Expiration;
            }
        }
        public string value { get; set; }
        public long expiration
        {
            get
            {
                return 0;
            }
            set
            {
                Expiration = new DateTime(1970, 1, 1).AddMilliseconds(value);
            }
        }
    }
}
