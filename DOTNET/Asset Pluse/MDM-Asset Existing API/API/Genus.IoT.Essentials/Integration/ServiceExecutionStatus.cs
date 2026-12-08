namespace Genus.IoT.Essentials.Integration
{
    public enum ServiceExecutionStatus
    {
        Success,
        ServerNotReachable,
        Timeout,
        Error500,
        SomeOtherError,
        Unhandled,
        AuthenticationFailure,
        BadRequest,
        None,
    }
}
