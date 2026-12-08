using System;

namespace Genus.IoT.Essentials.Integration
{
    public class IntegrationOperationException : ApplicationException
    {
        public string InstanceID { get; set; }
        private IntegrationOperationException(Exception innerException, string instanceID, string message)
            : base(message, innerException)
        {
            InstanceID = instanceID;
        }
        public static IntegrationOperationException GetInstance(Exception innerException, string instanceID, string operationName,
            string message = null)
        {
            string errorMessage = null;
            if (string.IsNullOrEmpty(message))
            {
                errorMessage = $"Error executing the '{operationName}' request with messageId " +
                    $"{instanceID}.";
            }
            else
            {
                errorMessage = message;
            }

            return new IntegrationOperationException(innerException, instanceID, errorMessage);
        }
    }
}