using Genus.IoT.Essentials.Web;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace API.Validation
{
    public class MeterSwapValidation
    {
        public static OperationDetails ValidateMeterSwapRequest(MeterSwapRequestModel request)
        {
            var errors = new Dictionary<string, string>();

            // -------------------------
            // TOP LEVEL VALIDATION
            // -------------------------

            if (string.IsNullOrWhiteSpace(request?.transactionId))
                errors["transactionId"] = "ERROR: transactionId cannot be empty";

            if (string.IsNullOrWhiteSpace(request?.operationType))
                errors["operationType"] = "ERROR: operationType cannot be empty";

            if (request?.source == null)
                errors["source"] = "ERROR: source cannot be empty";

            if (request?.target == null)
                errors["target"] = "ERROR: target cannot be empty";

            OperationDetails response = new OperationDetails();

            if (errors.Any())
            {
                response.Status = OperationStatus.ValidationFailure;
                //response.Messages = [string.Join(", ", errors.Select(x => $"{x.Key}: {x.Value}"))];
                response.Messages = [System.Text.Json.JsonSerializer.Serialize(errors)];
                return response;
            }

            // -------------------------
            // CONSUMER SWAPPING VALIDATION
            // -------------------------

            //if (request.operationType.Equals("CONSUMERSWAPPING", StringComparison.OrdinalIgnoreCase))
            //{
                ValidateConsumer(request.source.consumer, "source.consumer", errors);
                ValidateConsumer(request.target.consumer, "target.consumer", errors);
            //}

            if (errors.Any())
            {
                response.Status = OperationStatus.ValidationFailure;
                response.Messages = [System.Text.Json.JsonSerializer.Serialize(errors)];
                return response;
            }

            return null;
        }
        private static void ValidateConsumer(ConsumerSwapModel consumer, string prefix, Dictionary<string, string> errors)
        {
            if (consumer == null)
            {
                errors[prefix] = $"ERROR: {prefix} cannot be empty";
                return;
            }

            //CheckString(consumer.consumerConnectionType, $"{prefix}.consumerConnectionType", errors);
            CheckString(consumer.OfficeHierarchy, $"{prefix}.OfficeHierarchy", errors);
            CheckString(consumer.NetworkHierarchy, $"{prefix}.NetworkHierarchy", errors);
            CheckString(consumer.consumerNumber, $"{prefix}.consumerNumber", errors);
            //CheckString(consumer.consumerName, $"{prefix}.consumerName", errors);
            //CheckString(consumer.consumerAddress, $"{prefix}.consumerAddress", errors);
            //CheckString(consumer.tariffCode, $"{prefix}.tariffCode", errors);
            //CheckString(consumer.sanctionedLoadUnit, $"{prefix}.sanctionedLoadUnit", errors);
            //CheckString(consumer.sanctionedLoad, $"{prefix}.sanctionedLoad", errors);
        }
        private static void CheckString(string value, string field, Dictionary<string, string> errors)
        {
            if (string.IsNullOrWhiteSpace(value))
                errors[field] = $"ERROR: {field} cannot be empty";
        }
    }
}
