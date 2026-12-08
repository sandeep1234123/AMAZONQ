using System.Globalization;
using System.Net;
using Dapper;
using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.Message.Broker.Helpers;
using Genus.Message.Broker.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Npgsql;
public class JobRepository:IJobRepository
{
    private readonly ILogger<JobRepository> _logger;
    private readonly DatabaseConfig _dbConfig;
    private readonly MessageBrokerConfig _messageBrokerConfig;
    public JobRepository(DatabaseConfig dbConfig, ILogger<JobRepository> logger, MessageBrokerConfig messageBrokerConfig)
    {
        _logger = logger;
        _dbConfig = dbConfig;
        _messageBrokerConfig = messageBrokerConfig;
    }


    public string GetExchangeNameByCommandCode(string commandcode)
    {
        var exchangeName = string.Empty;
        switch (commandcode)
        {
            case "READ_BILL":
            case "READ_BILL_ENTRIES":
            case "READ_BILL_BY_RANGE":
            case "READ_EVENT":
            case "READ_EVENT_ENTRIES":
            case "READ_EVENT_DATES":
            case "READ_DAILY_ENERGY":
            case "READ_DAILY_ENERGY_ENTRIES":
            case "READ_DAILY_ENERGY_DATES":
            case "READ_LOAD_SURVEY":
            case "READ_LOAD_SURVEY_ENTRIES":
            case "READ_LOAD_SURVEY_DATES":
            case "READ_ALL":
            case "READ_INSTANT":
            case "READ_NAMEPLATE":
            case "READ_VOLTAGE_EVENTS":
            case "READ_VOLTAGE_EVENTS_BY_ENTRY":
            case "READ_CURRENT_EVENTS":
            case "READ_CURRENT_EVENTS_BY_ENTRY":
            case "READ_ CURRENT_EVENTS_BY_ENTRY":
            case "READ_POWER_EVENTS":
            case "READ_POWER_EVENTS_BY_ENTRY":
            case "READ_TRANS_EVENTS":
            case "READ_TRANS_EVENTS_BY_ENTRY":
            case "READ_OTHER_EVENTS":
            case "READ_OTHER_EVENTS_BY_ENTRY":
            case "READ_CONTROL_EVENTS":
            case "READ_CONTROL_EVENTS_BY_ENTRY":
            case "READ_NONROLLOVER_EVENTS":
            case "READ_NONROLLOVER_EVENTS_BY_ENTRY":
                exchangeName = RabbitMQHelper.READ_SERVICE_CREATE_EXCHANGE;
                break;
            case "SET_METER_RTC":
            case "SET_GENERATE_BILL":
            case "SET_AUTO_BILLING_DATE":
            case "SET_PROFILE_CAPTURE_PERIOD":
            case "SET_DEMAND_INTEGRATION_PERIOD":
            case "SET_LOAD_LIMIT":
            
            case "SET_METRING_MODE":
            case "SET_METERING_MODE":
            case "SET_RELAY_CONFIGURATION":
            case "SET_OPERATING_MODE":
                exchangeName = RabbitMQHelper.GENERAL_SETTINGS_CREATE_EXCHANGE;
                break;
            case "MANAGE_LOAD_LIMIT":
                exchangeName = RabbitMQHelper.PEAK_LOAD_MANAGEMENT_CREATE_EXCHANGE;
                break;
            case "LOAD_SWITCH_OPERATION":
            case "SET_CONNECTION":
            case "STREETLIGHT_RELAY_OPERATION":
                exchangeName = RabbitMQHelper.RCDC_CREATE_EXCHANGE;
                break;
            case "METER_FOTA":
                exchangeName = RabbitMQHelper.FOTA_CREATE_EXCHANGE;
                break;
        }
        return exchangeName;
    }

    public async Task<MdasBridgeResponse> SaveMeterJob(MeterJobRequest jobRequest, string? createdBy, long? jobScheduleId)
    {
        MdasBridgeResponse mdasBridgeResponse = new MdasBridgeResponse();
        switch (jobRequest.commandcode)
        {
            case "READ_BILL":
            case "READ_BILL_ENTRIES":
            case "READ_BILL_BY_RANGE":
            case "READ_EVENT":
            case "READ_EVENT_ENTRIES":
            case "READ_EVENT_DATES":
            case "READ_DAILY_ENERGY":
            case "READ_DAILY_ENERGY_ENTRIES":
            case "READ_DAILY_ENERGY_DATES":
            case "READ_LOAD_SURVEY":
            case "READ_LOAD_SURVEY_ENTRIES":
            case "READ_LOAD_SURVEY_DATES":
            case "READ_ALL":
            case "READ_INSTANT":
            case "READ_NAMEPLATE":
            case "READ_VOLTAGE_EVENTS":
            case "READ_VOLTAGE_EVENTS_BY_ENTRY":
            case "READ_CURRENT_EVENTS":
            case "READ_CURRENT_EVENTS_BY_ENTRY":
            case "READ_ CURRENT_EVENTS_BY_ENTRY":
            case "READ_POWER_EVENTS":
            case "READ_POWER_EVENTS_BY_ENTRY":
            case "READ_TRANS_EVENTS":
            case "READ_TRANS_EVENTS_BY_ENTRY":
            case "READ_OTHER_EVENTS":
            case "READ_OTHER_EVENTS_BY_ENTRY":
            case "READ_CONTROL_EVENTS":
            case "READ_CONTROL_EVENTS_BY_ENTRY":
            case "READ_NONROLLOVER_EVENTS":
            case "READ_NONROLLOVER_EVENTS_BY_ENTRY":
                mdasBridgeResponse = await InsertMeterReadJob(jobRequest,createdBy,jobScheduleId);
                break;
            case "SET_METER_RTC":
            case "SET_GENERATE_BILL":
            case "SET_AUTO_BILLING_DATE":
            case "SET_PROFILE_CAPTURE_PERIOD":
            case "SET_DEMAND_INTEGRATION_PERIOD":
            case "SET_LOAD_LIMIT":            
            case "SET_METRING_MODE":
            case "SET_METERING_MODE":
            case "SET_RELAY_CONFIGURATION":
            case "SET_OPERATING_MODE":
                mdasBridgeResponse = await InsertMeterSettingJob(jobRequest, createdBy,jobScheduleId);
                break;
            case "LOAD_SWITCH_OPERATION":
            case "SET_CONNECTION":
            case "STREETLIGHT_RELAY_OPERATION":
                mdasBridgeResponse = await InsertMeterRCDCJob(jobRequest, createdBy,jobScheduleId);
                break;
            case "METER_FOTA":
                mdasBridgeResponse = await InsertMeterFirmwareJob(jobRequest,  createdBy, jobScheduleId);
                break;
            case "MANAGE_LOAD_LIMIT":
                mdasBridgeResponse = await InsertPeakLoadManagementJob(jobRequest, createdBy, jobScheduleId);
                break;
            default:
                mdasBridgeResponse = null;
                break;
        }

        return mdasBridgeResponse;
    }

    public async Task<MdasBridgeResponse> SaveMeterJobList(List<MeterJobModel> meterJobs, string commandCode)
    {
        MdasBridgeResponse mdasBridgeResponse = new MdasBridgeResponse();
        switch (commandCode)
        {
            case "READ_BILL":
            case "READ_BILL_ENTRIES":
            case "READ_BILL_BY_RANGE":
            case "READ_EVENT":
            case "READ_EVENT_ENTRIES":
            case "READ_EVENT_DATES":
            case "READ_DAILY_ENERGY":
            case "READ_DAILY_ENERGY_ENTRIES":
            case "READ_DAILY_ENERGY_DATES":
            case "READ_LOAD_SURVEY":
            case "READ_LOAD_SURVEY_ENTRIES":
            case "READ_LOAD_SURVEY_DATES":
            case "READ_ALL":
            case "READ_INSTANT":
            case "READ_NAMEPLATE":
            case "READ_VOLTAGE_EVENTS":
            case "READ_VOLTAGE_EVENTS_BY_ENTRY":
            case "READ_CURRENT_EVENTS":
            case "READ_CURRENT_EVENTS_BY_ENTRY":
            case "READ_ CURRENT_EVENTS_BY_ENTRY":
            case "READ_POWER_EVENTS":
            case "READ_POWER_EVENTS_BY_ENTRY":
            case "READ_TRANS_EVENTS":
            case "READ_TRANS_EVENTS_BY_ENTRY":
            case "READ_OTHER_EVENTS":
            case "READ_OTHER_EVENTS_BY_ENTRY":
            case "READ_CONTROL_EVENTS":
            case "READ_CONTROL_EVENTS_BY_ENTRY":
            case "READ_NONROLLOVER_EVENTS":
            case "READ_NONROLLOVER_EVENTS_BY_ENTRY":
              //  mdasBridgeResponse = await InsertMeterReadJob(jobRequest, createdBy, jobScheduleId);
                break;
            case "SET_METER_RTC":
            case "SET_GENERATE_BILL":
            case "SET_AUTO_BILLING_DATE":
            case "SET_PROFILE_CAPTURE_PERIOD":
            case "SET_DEMAND_INTEGRATION_PERIOD":
            case "SET_LOAD_LIMIT":
            case "SET_METRING_MODE":
            case "SET_METERING_MODE":
            case "SET_RELAY_CONFIGURATION":
            case "SET_OPERATING_MODE":
               // mdasBridgeResponse = await InsertMeterSettingJob(jobRequest, createdBy, jobScheduleId);
                break;
            case "LOAD_SWITCH_OPERATION":
            case "SET_CONNECTION":
                mdasBridgeResponse = await InsertMeterRCDCJobList(meterJobs);
                break;
            case "METER_FOTA":
               // mdasBridgeResponse = await InsertMeterFirmwareJob(jobRequest, createdBy, jobScheduleId);
                break;
            case "MANAGE_LOAD_LIMIT":
               // mdasBridgeResponse = await InsertPeakLoadManagementJob(jobRequest, createdBy, jobScheduleId);
                break;
            default:
                mdasBridgeResponse = null;
                break;
        }

        return mdasBridgeResponse;
    }

    public async Task<MdasBridgeResponse> InsertMeterRCDCJobList(List<MeterJobModel> meterJobs)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        
        var meters = meterJobs.Select(x=>x.meterid).ToArray();
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var updateQuery = @"update mdas.meter_rcdc_jobs set  
                        bridgetype='CANCELLED',updateddate = now() 
                        where meterid = Any(@meters) and jobstatus = 0 and bridgetype != 'CANCELLED'; ";

            await connection.ExecuteAsync(updateQuery, new { meters }, commandTimeout: 200);

            var query = @"
                INSERT INTO mdas.meter_rcdc_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate, bridgetype, jobstatus, createdby,jobscheduleid, inputjson)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype, @jobstatus,@createdby,@jobscheduleid,@inputjson);
                ";
            var result = await connection.ExecuteAsync(query, meterJobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
       
        return response;
    }

    public async Task<MdasBridgeResponse> DeleteMeterRCDCJobList(string jobId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();

        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var deleteQuery = @"delete from  mdas.meter_rcdc_jobs 
                        where jobid = @jobId ";

            var result = await connection.ExecuteAsync(deleteQuery, new { jobId }, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }

        return response;
    }

    public async Task<MdasBridgeResponse> InsertMeterRCDCJob(MeterJobRequest jobRequest
        ,string createdBy, long? jobScheduleId = null)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach(var meterid in jobRequest.meters) 
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = jobRequest.commandcode;
            meterJobModel.payload = jobRequest.payload;
            meterJobModel.clientid = jobRequest.clientid;
            meterJobModel.jobid = jobRequest.jobid;
            meterJobModel.callbackurl = jobRequest.callbackurl;
            meterJobModel.priority = jobRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_rcdc_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype, jobstatus, createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype, 0,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }

    public async Task<List<PendingDisconnectJobModel>> GetPendingDisconnectJobs()
    {
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            return (await connection.QueryAsync<PendingDisconnectJobModel>("select * from mdas.get_pending_disconnect_jobs();", commandTimeout: 300)).ToList();
        }
    }

    public async Task<MdasBridgeResponse> InsertMeterReadJob(MeterJobRequest jobRequest
        ,  string? createdby,
            long? jobScheduleId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach (var meterid in jobRequest.meters)
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = jobRequest.commandcode;
            meterJobModel.payload = jobRequest.payload;
            meterJobModel.clientid = jobRequest.clientid;
            meterJobModel.jobid = jobRequest.jobid;
            meterJobModel.callbackurl = jobRequest.callbackurl;
            meterJobModel.priority = jobRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdby;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_read_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype,jobstatus,createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype,0,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }

    public async Task<MdasBridgeResponse> InsertPeakLoadManagementJob(MeterJobRequest jobRequest
        , string createdBy, long? jobScheduleId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach (var meterid in jobRequest.meters)
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = jobRequest.commandcode;
            meterJobModel.payload = jobRequest.payload;
            meterJobModel.clientid = jobRequest.clientid;
            meterJobModel.jobid = jobRequest.jobid;
            meterJobModel.callbackurl = jobRequest.callbackurl;
            meterJobModel.priority = jobRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_peak_load_manage_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype,jobstatus,createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype,0,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }


    public async Task<MdasBridgeResponse> InsertMeterFirmwareJob(MeterJobRequest jobRequest
        , string createdBy, long? jobScheduleId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach (var meterid in jobRequest.meters)
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = jobRequest.commandcode;
            meterJobModel.payload = jobRequest.payload;
            meterJobModel.clientid = jobRequest.clientid;
            meterJobModel.jobid = jobRequest.jobid;
            meterJobModel.callbackurl = jobRequest.callbackurl;
            meterJobModel.priority = jobRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_firmware_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype,jobstatus,createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype,0,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }

    public async Task<MdasBridgeResponse> InsertMeterSettingJob(MeterJobRequest jobRequest
        , string? createdBy, long? jobScheduleId = null)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach (var meterid in jobRequest.meters)
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = jobRequest.commandcode;
            meterJobModel.payload = jobRequest.payload;
            meterJobModel.clientid = jobRequest.clientid;
            meterJobModel.jobid = jobRequest.jobid;
            meterJobModel.callbackurl = jobRequest.callbackurl;
            meterJobModel.priority = jobRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_setting_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype,jobstatus,createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype,0,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }
    public async Task<MdasBridgeResponse> InsertPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests
        , string createdBy, long? jobScheduleId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<PrepaidParameterJobModel> jobs = new List<PrepaidParameterJobModel>();
        List<MeterJobModel> rcdcJobs = new List<MeterJobModel>();
        foreach (var job in prepaidParameterRequests)
        {
            PrepaidParameterJobModel meterJobModel = new PrepaidParameterJobModel();
            meterJobModel.meterid = job.MeterId;
            meterJobModel.currentbalance = job.CurrentBalance;
            meterJobModel.currentbalancedate = DateTime.ParseExact( job.CurrentBalanceDate,"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);
            meterJobModel.lastrechargeamount = job.LastRechargeAmount;
            meterJobModel.lastrechargedate = DateTime.ParseExact(job.LastRechargeDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            meterJobModel.balanceatlastrecharge = job.BalanceAtLastRecharge;
            meterJobModel.islowbalance = job.IsLowBalance;
            meterJobModel.loadlimitvalue = job.LoadLimitValue;
            meterJobModel.relayswitchaction = job.RelaySwitchAction;
            meterJobModel.jobid = job.jobid;
            meterJobModel.clientid = job.clientid;
            meterJobModel.priority = job.priority;
            meterJobModel.callbackurl = job.callbackurl;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid=jobScheduleId;
            jobs.Add(meterJobModel);

            if (job.RelaySwitchAction != null)
            {
                MeterJobModel rcdcJob = new MeterJobModel();
                rcdcJob.jobid = job.jobid;
                rcdcJob.clientid = job.clientid;
                rcdcJob.commandcode = "PREPAID_PARAMETERS";
                rcdcJob.payload = job.RelaySwitchAction == 1 ? "Connect" : "Disconnect";
                rcdcJob.createdby = createdBy;
                rcdcJob.priority = 0;
                rcdcJob.bridgetype= _messageBrokerConfig.QueueType;
                rcdcJob.callbackurl = job.callbackurl;
                rcdcJob.jobscheduleid = jobScheduleId;
                rcdcJobs.Add(rcdcJob);
            }
        }
        if (rcdcJobs.Count > 0)
        {
            var rcdcQuery = @"
                INSERT INTO mdas.meter_rcdc_jobs(
	                meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                , createddate,  bridgetype, jobstatus, createdby,jobscheduleid)
	                VALUES (@meterid, @commandcode, @payload, @jobid
                , @priority, @clientid, @callbackurl
                , now(), @bridgetype, 0,@createdby,@jobscheduleid);
                ";
            using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
            {
                await connection.OpenAsync();
                await connection.ExecuteAsync(rcdcQuery, rcdcJobs, commandTimeout: 200);
            }
        }
        var query = @"
                INSERT INTO mdas.meter_prepaid_parameter_jobs(
	 meterid, currentbalance, currentbalancedate, lastrechargeamount, lastrechargedate, balanceatlastrecharge, islowbalance, relayswitchaction, loadlimitvalue, jobid, clientid, priority, callbackurl
, createddate,  jobstatus, bridgetype,createdby,jobscheduleid)
	VALUES ( @meterid, @currentbalance, @currentbalancedate, @lastrechargeamount
, @lastrechargedate, @balanceatlastrecharge, @islowbalance, @relayswitchaction
, @loadlimitvalue, @jobid, @clientid, @priority, @callbackurl
, now(),0,@bridgetype,@createdby,@jobscheduleid);
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }

    public async Task<MdasBridgeResponse> InsertTOUJob(TouJobRequest touRequest
        , string createdBy, long? jobScheduleId)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();
        List<MeterJobModel> jobs = new List<MeterJobModel>();
        foreach (var meterid in touRequest.meters)
        {
            MeterJobModel meterJobModel = new MeterJobModel();
            meterJobModel.meterid = meterid;
            meterJobModel.commandcode = touRequest.commandcode;
            meterJobModel.payload = null;// touRequest.payload;
            meterJobModel.clientid = touRequest.clientid;
            meterJobModel.jobid = touRequest.jobid;
            meterJobModel.callbackurl = touRequest.callbackurl;
            meterJobModel.priority = touRequest.priority;
            meterJobModel.bridgetype = _messageBrokerConfig.QueueType;
            meterJobModel.createdby = createdBy;
            meterJobModel.jobscheduleid = jobScheduleId;
            jobs.Add(meterJobModel);
        }

        var query = @"
                INSERT INTO mdas.meter_tou_jobs(
	 meterid, commandcode, payload, jobid, priority, clientid
, callbackurl, createddate,  jobstatus, bridgetype,createdby,jobscheduleid)
	VALUES (@meterid, @commandcode, @payload, @jobid, @priority, @clientid
, @callbackurl, now(),0,@bridgetype,@createdby,@jobscheduleid);;
                ";
        using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
        {
            await connection.OpenAsync();
            var result = await connection.ExecuteAsync(query, jobs, commandTimeout: 200);
            response.StatusCode = 201;
            response.Message = result.ToString();
        }
        return response;
    }

    public Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest)
    {
        throw new NotImplementedException();
    }
}
