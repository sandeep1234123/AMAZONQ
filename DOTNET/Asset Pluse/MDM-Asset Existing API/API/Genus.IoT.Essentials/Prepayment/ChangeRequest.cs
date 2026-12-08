using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Prepayment
{
    public enum ChangeType
    {
        None = 0,
        MeteringMode = 1,
        PaymentMode = 2
    }
    public class ChangeRequest
    {
        public string RequestID { get; set; }
        public ChangeType ChangeType { get; set; }
        public string ConsumerNumber { get; set; }
        public string ConsumerName { get; set; }
        public string MeterID { get; set; }
        public DateTime EffectiveDateOfChange { get; set; }
        public DateTime DateOfReceiving { get; set; } = DateTime.Now;
        public string RawRequest { get; set; }
        public Dictionary<string, object> Extensions { get; set; }
        public ChangeRequest()
        {
            Extensions = new Dictionary<string, object>();
        }
        public string Serilaize()
        {
            JsonSerializerOptions options = new JsonSerializerOptions()
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new JsonStringEnumConverter() }
            };
            
            string serializedContent = JsonSerializer.Serialize(this, this.GetType(), options);

            return serializedContent;
        }


        public static TType Deserilaize<TType>(string content)
        {
            JsonSerializerOptions options = new JsonSerializerOptions()
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new JsonStringEnumConverter() }
            };

            TType deserializedContent = JsonSerializer.Deserialize<TType>(content, options);

            return deserializedContent;
        }
    }
}
