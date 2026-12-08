using System;

namespace Genus.IoT.Essentials.IdentityManagement
{
    public class AuthenticationRequest
    {
        public string UserName { get; set; }
        public string Realm { get; set; }
        public string Nonce { get; set; }
        public uint NC { get; set; }
        public string Uri { get; set; }
        public string HttpMethod { get; set; }
        public string Opaque { get; set; }
        public string QoS { get; set; }
        public string Response { get; set; }
        public DateTime ReceiveDateTime { get; set; } = DateTime.UtcNow;
        public string Agent { get; set; }
    }
}
