using System.Text.Json;
using System.Collections.Generic;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Feature
    {
        public string Name { get; set; }
        public bool IsEnabled { get; set; } = true;
        public Dictionary<string, object> Attributes { get; set; }
        public Feature ()
        {
            Attributes = new Dictionary<string, object>();
            this.Name = this.GetType().Name;
        }

        internal Feature(Feature feature)
        {
            this.Name = feature.Name;
            this.IsEnabled = feature.IsEnabled;
            this.Attributes = feature.Attributes;
        }

        public TType GetAttribute<TType> (string name, TType defaultValue)
        {
            TType returnValue = defaultValue;

            if (Attributes.ContainsKey(name))
            {
                JsonValueKind jsonValueKind = ((JsonElement)Attributes[name]).ValueKind;
                string valueAsString = Attributes[name].ToString();

                switch (jsonValueKind)
                {
                    case JsonValueKind.Array:
                        {
                            returnValue = System.Text.Json.JsonSerializer.Deserialize<TType>(valueAsString);
                            break;
                        }

                    default:
                        {
                            if (typeof(TType) == typeof(System.DateTime))
                            {
                                System.DateTime valueAsDatetime = System.DateTime.ParseExact(valueAsString, 
                                    new string[] { "dd/MM/yyyy", "dd-MM-yyyy" },
                                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal);
                                returnValue = (TType)System.Convert.ChangeType(valueAsDatetime, typeof(TType));

                            }
                            else
                            {
                                returnValue = (TType)System.Convert.ChangeType(valueAsString, typeof(TType));
                            }
                            break;
                        }
                }
            }

            return returnValue;
        }

        public void SetAttribute(string name, object value)
        {
            Attributes[name] = value;
        }
    }
}
