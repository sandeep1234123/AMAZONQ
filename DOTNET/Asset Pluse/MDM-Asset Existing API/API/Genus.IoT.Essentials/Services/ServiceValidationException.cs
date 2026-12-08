using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Services
{
    public class ServiceValidationException : ApplicationException
    {
        public string InstanceID { get; private set; }

        public string[] ValidationErrors { get; private set; }
        private ServiceValidationException(string instanceID, string[] validationErrors, string operationName = null)
            : base($"Error executing the request with messageId {instanceID}.")
        {
            InstanceID = instanceID;
            ValidationErrors = validationErrors;
        }
        public static ServiceValidationException GetInstance(string instanceID, string[] validationErrors, string operationName = null)
        {
            return new ServiceValidationException(instanceID, validationErrors, operationName);
        }
    }
}
