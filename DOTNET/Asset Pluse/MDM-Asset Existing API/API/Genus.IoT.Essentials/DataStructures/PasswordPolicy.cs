namespace Genus.IoT.Essentials.DataStructures
{
    public class PasswordPolicy
    {
        public int MinLength { get; set; }
        public int MaxLength { get; set; }
        public bool IsLowerCaseRequired { get; set; }
        public bool IsUpperCaseRequired { get; set; }
        public bool IsNumberRequired { get; set; }
        public bool IsSpecialCharacterRequired { get; set; }
    }
}
