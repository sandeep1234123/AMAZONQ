using System;
using System.Collections;
using System.Runtime.Serialization;
using System.Text;

namespace Genus.IoT.DataPersistence
{
    public class DataPersistenceException : ApplicationException
    {
        //public string MethodName { get; set; }
        //public string SourceFilePath { get; set; }
        //public int SourceLineNumber { get; set; }
        //public string QueryBeingExecuted { get; set; }
        //public Hashtable QueryParameters { get; set; }

        public DataPersistenceException() : base()
        {

        }
        public DataPersistenceException(string message) : base(message)
        {

        }
        public DataPersistenceException(Exception exception) : base(exception.Message, exception)
        {

        }
        public DataPersistenceException(string message, Exception innerException) : base(message, innerException)
        {

        }
        public string ToJson()
        {
            //create error json for all the property
            return null;
        }
        protected DataPersistenceException(SerializationInfo info, StreamingContext context) : base(info, context)
        {

        }
        public static DataPersistenceException GetInstance(Exception exception, string methodName, string sourceFilePath,
            int sourceFileNumber, string queryBeingExecuted, Hashtable queryParameters)
        {
            StringBuilder stringRepresentation = new StringBuilder();
            stringRepresentation.Append(exception.Message);
            stringRepresentation.Append($", MethodName: {methodName}");
            stringRepresentation.Append($", SourceFilePath: {sourceFilePath}");
            stringRepresentation.Append($", SourceLineNumber: {sourceFileNumber}");
            stringRepresentation.Append($", QueryBeingExecuted: {queryBeingExecuted}");

            if (queryParameters?.Keys.Count > 0)
            {
                int indexer = 1;
                foreach (var queryParameter in queryParameters.Keys)
                {
                    stringRepresentation.Append($", ({indexer}) ParameterName: {queryParameter}, ParameterValue: {queryParameters[queryParameter]}");
                    indexer++;
                }
            }

            return new DataPersistenceException(stringRepresentation.ToString(), exception);
        }
    }
}
