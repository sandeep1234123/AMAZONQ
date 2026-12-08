using System;

namespace Genus.IoT.Essentials.Integration
{
    public class AuthenticationFailureException : SystemException
    {
        public string MorePreciseReason { get; set; }
        public AuthenticationFailureException()
        { }
        public AuthenticationFailureException(string? message) : base(message) { }
        public AuthenticationFailureException(string? message, Exception? innerException)
            : base(message, innerException) { }
    }
}
