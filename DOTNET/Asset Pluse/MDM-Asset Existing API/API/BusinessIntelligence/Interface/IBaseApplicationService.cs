using System.Collections.Generic;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;

namespace BusinessIntelligence.Interface
{
    public interface IBaseApplicationService : IResourceService
    {
        bool Delete(Dictionary<string, object> parameters, string operationName = null);
        object UpdateObject(Dictionary<string, object> parameters, string operationName = null);
        bool Update(Dictionary<string, object> parameters, string operationName = null);
        bool UpdateSM(Dictionary<string, object> parameters, string operationName = null);

        //(bool, string) Update(Dictionary<string, object> parameters, bool isSuccess, string message, string operationName);
    }
}
