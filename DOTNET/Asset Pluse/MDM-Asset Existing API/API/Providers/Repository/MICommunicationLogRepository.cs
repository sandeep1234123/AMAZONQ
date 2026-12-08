using Genus.IoT.DataPersistence;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository;

public class MICommunicationLogRepository : BaseApplicationRepository, IMICommunicationLogRepository
{
    public MICommunicationLogRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
    {
        
    }
    public void Save(MICommunicationLog log)
    {
        using (DataLibraryHelper helper = GetDataLibraryInstance())
        {
            string sql = @"
                INSERT INTO mi_communicationlog
                (
                    mtrno,
                    installtype,
                    requestpayload,
                    responsepayload,
                    statuscode,
                    status,
                    remarks,
                    createddate
                )
                VALUES
                (
                    @mtrno,
                    @installtype,
                    @requestpayload,
                    @responsepayload,
                    @statuscode,
                    @status,
                    @remarks,
                    @createddate
                )";

            ParameterCollection parameters =
                new ParameterCollection();

            parameters.Add("@mtrno", log.MtrNo);
            parameters.Add("@installtype", log.InstallType);
            parameters.Add("@requestpayload", log.RequestPayload);
            parameters.Add("@responsepayload", log.ResponsePayload);
            parameters.Add("@statuscode", log.StatusCode);
            parameters.Add("@status", log.Status);
            parameters.Add("@remarks", log.Remarks);
            parameters.Add("@createddate", log.CreatedDate);

            helper.SQLExecuteNonQuery(sql, parameters);
        }
    }
}