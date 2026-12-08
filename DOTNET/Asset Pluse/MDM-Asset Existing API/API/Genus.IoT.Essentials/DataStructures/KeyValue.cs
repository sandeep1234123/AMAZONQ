namespace Genus.IoT.Essentials.DataStructures
{
    public class KeyValue
    {
        public string Key { get; set; }
        public string Value { get; set; }

        public KeyValue(string key, string value)
        {
            Key = key?.Trim();
            Value = value?.Trim();
        }

        public static KeyValue BuildInstance(string delimitedString, char[] delimiter)
        {
            KeyValue keyValue = null;

            string[] KeyValuePair = delimitedString.Split(delimiter);

            if (KeyValuePair.Length > 1)
            {
                keyValue = new KeyValue(KeyValuePair[0], KeyValuePair[1]);
            }
            else
            {
                keyValue = new KeyValue(KeyValuePair[0], null);
            }

            return keyValue;
        }
    }
}
