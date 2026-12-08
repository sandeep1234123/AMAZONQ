using System;
using System.Collections;

namespace Genus.IoT.DataPersistence
{
    public class ParameterCollection
    {
        internal Hashtable Parameters { get; }
        public ParameterCollection()
        {
            Parameters = new Hashtable();
        }
        public void Add<TType>(string parameterName, Nullable<TType> parameter)
         where TType : struct
        {
            if (parameter.HasValue)
            {
                Parameters[parameterName] = parameter.Value;
            }
            else
            {
                Parameters[parameterName] = DBNull.Value;
            }
        }
        public void Add(string parameterName, string parameter)
        {
            if (parameter != null)
            {
                Parameters[parameterName] = parameter;
            }
            else
            {
                Parameters[parameterName] = DBNull.Value;
            }
        }
        public void Add(string parameterName, object parameter)
        {
            if (parameter != null)
            {
                Parameters[parameterName] = parameter;
            }
            else
            {
                Parameters[parameterName] = DBNull.Value;
            }
        }
        public void AddAsString(string parameterName, object parameter)
        {
            if (parameter != null)
            {
                Parameters[parameterName] = parameter.ToString();
            }
            else
            {
                Parameters[parameterName] = DBNull.Value;
            }
        }
        public void Add(string parameterName, DateTime parameter)
        {
            if (DateTime.MinValue != parameter)
            {
                Parameters[parameterName] = parameter;
            }
            else
            {
                Parameters[parameterName] = DBNull.Value;
            }
        }

        public void Remove(string parameterName)
        {
            if(Parameters.ContainsKey(parameterName))
            {
                Parameters.Remove(parameterName);
            }
        }
    }
}
