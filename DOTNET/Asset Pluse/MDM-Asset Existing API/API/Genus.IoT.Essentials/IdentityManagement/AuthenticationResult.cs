public enum AuthenticationResult
{
    InvalidRealm,
    InvalidNonce,
    NonceExpired,
    Success,
    UserValidPasswordInvalid,
    UserInvalid,
    PasswordExpired,
    FirstLoginIn,
    None
}