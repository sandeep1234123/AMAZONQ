namespace Genus.IoT.Essentials.Logging
{
    public class Variable
    {
        public string Name { get; }
        public object Value { get; }
        public Variable(string name, object value)
        {
            Name = name;
            Value = value;
        }
    }
}
