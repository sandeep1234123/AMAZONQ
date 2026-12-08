namespace Genus.IoT.Essentials.IdentityManagement
{
    public class AuthenticationConfiguration
    {
        public uint NonceValidityPeriodInSecs { get; set; } = 100;

        public string Realm { get; set; } = "Genus.HES";
    }
}
