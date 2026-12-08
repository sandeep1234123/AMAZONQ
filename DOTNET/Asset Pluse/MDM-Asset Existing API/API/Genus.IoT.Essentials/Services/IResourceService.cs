using System;
using System.Collections.Generic;
using System.Data;
using Genus.IoT.Essentials.DataStructures;

namespace Genus.IoT.Essentials.Services
{
    public interface IResourceService
    {
        DataTable GetList(RangeRequest rangeRequest);
        DataTable GetMCOList(RangeRequest rangeRequest);
        DataTable GetNSCList(RangeRequest rangeRequest, string type,  string p_offhierarchy, string p_offhierarchy_name);
        DataTable GetErrorList(RangeRequest rangeRequest);
        DataTable GetErrorListSM(RangeRequest rangeRequest);
        DataTable GetListSm(RangeRequest rangeRequest);
        string AddInitialMaster_MSEDCL(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        string Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        string MSEDCL_Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        List<ResponseArray1> AddNew_DTCmaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        List<ResponseArray1> AddNew_Feedermaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        List<ResponseArray1> AddNew_Substationmaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        string MI_Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        //(bool, string) Update(Dictionary<string, object> parameters, bool isSuccess, string message, string operationName);
    }
    public class ResponseArray1
    {
        public string REQUEST_ID { get; set; }
        public string STATUS { get; set; }
        public string DESCRIPTION { get; set; }
    }
    

}
