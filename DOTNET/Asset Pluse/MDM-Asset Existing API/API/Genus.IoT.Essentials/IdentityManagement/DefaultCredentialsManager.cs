using System;
using System.Security.Cryptography;
using System.Text;

namespace Genus.IoT.Essentials.IdentityManagement
{
    public class DefaultCredentialsManager : ICredentialManager
    {
        private ICredentialStore CredentialStore { get; }

        public DefaultCredentialsManager(ICredentialStore credentialStore)
        {
            CredentialStore = credentialStore;
        }

        public AuthenticationResult ValidateCredentials(AuthenticationRequest userDetails)
        {
            //CredentialStore.CreateUser("Arun.Gupta", "2235cdf9a6320897aa11df4b35cf8262");
            //CredentialStore.UpdatePassword("Arun.Gupta", "2235cdf9a6320897aa11df4b35cf82621");
            //CredentialStore.UpdatePassword("Arun.Gupta", "2235cdf9a6320897aa11df4b35cf8262");


            AuthenticationResult output = AuthenticationResult.None;

            string ha1 = CredentialStore.GetStoredPassword(userDetails.UserName);

            if (ha1 is null)
            {
                output = AuthenticationResult.UserInvalid;
            }
            else
            {
                string ha2 = ComputeHash($"{userDetails.HttpMethod.ToUpper()}:{userDetails.Uri}");
                string finalOutput = ComputeHash($"{ha1}:{userDetails.Nonce}:{ha2}");

                if (userDetails.Response == finalOutput)
                {
                    output = AuthenticationResult.Success;
                }
                else
                {
                    output = AuthenticationResult.UserValidPasswordInvalid;
                }
            }

            return output;
        }
        public void CreateUser(string userID, string password)
        {
            CredentialStore.CreateUserCredential(userID, password);
        }
        public int UpdatePassword(string userID, string password)
        {
            return CredentialStore.UpdatePassword(userID, password);
        }

        private string ComputeHash(string input)
        {
            MD5 mD5 = MD5.Create();

            byte[] outPut = mD5.ComputeHash(Encoding.ASCII.GetBytes(input));
            string hash = BitConverter.ToString(outPut).Replace("-", "").ToLower();

            return hash;
        }
    }
}
