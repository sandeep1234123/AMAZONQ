using System;
using Genus.IoT.Essentials.Logging;

namespace Genus.IoT.DataPersistence
{
    public class ErrorRepository : BaseRepository, IErrorRepository
    {
        public ErrorRepository(ErrorStoreContext errorStoreContext) : base(errorStoreContext)
        {
        }

        public void Add(Error error)
        {
            ParameterCollection parameterCollection = new ParameterCollection();
            parameterCollection.Add<DateTime>("@ReportingTime", error.ReportingTime);
            parameterCollection.Add("@ReportingServer", error.ReportingServer);
            parameterCollection.Add("@ReportingProcessPhy", error.ReportingProcessPhy);
            parameterCollection.Add("@WorkingStage", error.ProcessingStage);
            parameterCollection.Add("@OriginalErrorMessage", error.Exception.Message);
            parameterCollection.Add("@StackTrace", error.Exception.StackTrace);

            parameterCollection.Add("@MessageID", error.MessageID);
            parameterCollection.Add("@DeviceID", error.DeviceID);
            parameterCollection.Add("@MessageType", error.MessageType);
            parameterCollection.Add<bool>("@IsPull", error.IsPull);
            parameterCollection.Add("@ReportingProcessLogical", error.ReportingProcessLogical);
            parameterCollection.Add("@WorkingSubStage", error.ProcessingSubStage);
            parameterCollection.Add("@InterpretedErrorMessage", error.InterpretedErrorMessage);
            parameterCollection.Add("@AdditionalInfo", error.AdditionalInfo);
            parameterCollection.Add("@Suggestion", error.Suggestion);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteStoreProcedure("sp_AddError", parameterCollection);
            }
        }
    }
}
