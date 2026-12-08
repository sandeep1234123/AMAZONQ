using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Integration
{
    public static class APIAccessHelper
    {
        
        public static APIAccessResult ExecuteAPI(HttpClient httpClient, HttpRequestMessage requestMessage, int timeoutInSeconds = 10)
        {
            HttpResponseMessage httpResponseMessage = null;
            string statusCode = "";
            Exception error = null;
            Stopwatch stopWatch = new Stopwatch();
            ServiceExecutionStatus serviceExecutionStatus = ServiceExecutionStatus.None;
            CancellationTokenSource cancelSignal = new CancellationTokenSource();

            Task<HttpResponseMessage> response = null;
            try
            {
                stopWatch.Start();
                response = httpClient.SendAsync(requestMessage);
                response.Wait(timeoutInSeconds * 1000);

                if (response.Status == TaskStatus.RanToCompletion)
                {
                    statusCode = $"{response.Result.StatusCode} ({(int)response.Result.StatusCode})";
                    switch (response.Result.StatusCode)
                    {
                        case HttpStatusCode.OK:
                        case HttpStatusCode.Accepted:
                        {
                                serviceExecutionStatus = ServiceExecutionStatus.Success;
                                httpResponseMessage = response.Result;
                                break;
                            }
                        case HttpStatusCode.InternalServerError:
                            {
                                serviceExecutionStatus = ServiceExecutionStatus.Error500;
                                httpResponseMessage = response.Result;
                                break;
                            }
                        case HttpStatusCode.BadRequest:
                            {
                                serviceExecutionStatus = ServiceExecutionStatus.BadRequest;
                                httpResponseMessage = response.Result;
                                break;
                            }
                        default:
                            {
                                serviceExecutionStatus = ServiceExecutionStatus.SomeOtherError;
                                httpResponseMessage = response.Result;
                                break;
                            }
                    }
                }
                else
                {
                    cancelSignal.Cancel();
                    serviceExecutionStatus = ServiceExecutionStatus.Timeout;
                    error = new TimeoutException($"No response from API {requestMessage.RequestUri} in {timeoutInSeconds} secs");
                }
            }
            catch (System.AggregateException ae)
            {
                error = ae;
                if (ae.InnerException is not null && ae.InnerException is System.Net.Http.HttpRequestException)
                {
                    if (ae.InnerException.InnerException is not null
                        && ae.InnerException.InnerException is System.Net.Sockets.SocketException)
                    {
                        SocketException se = ae.InnerException.InnerException
                            as System.Net.Sockets.SocketException;

                        if (se.ErrorCode == 10061 || se.ErrorCode == 10060)
                        {
                            serviceExecutionStatus = ServiceExecutionStatus.ServerNotReachable;
                            //No connection could be made because the target machine actively refused it
                        }
                    }
                }
                else if (ae.InnerException is not null
                    && ae.InnerException is TaskCanceledException)
                {
                    TaskCanceledException tce = ae.InnerException as TaskCanceledException;
                    if (tce.CancellationToken.IsCancellationRequested)
                    {
                        serviceExecutionStatus = ServiceExecutionStatus.Timeout;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex;
                serviceExecutionStatus = ServiceExecutionStatus.Unhandled;
                throw new Exception($"Error Accessing API. Service Execution Status: {serviceExecutionStatus}, Status Code: {statusCode}", ex);
            }
            finally
            {
                stopWatch.Stop();
            }

            return new APIAccessResult()
            {
                Status = serviceExecutionStatus,
                Request = requestMessage,
                Response = httpResponseMessage,
                RoundTripTimeInMilliSeconds = stopWatch.ElapsedMilliseconds,
                Error = error,
                HttpStatus = statusCode
            };
        }
    }
}
