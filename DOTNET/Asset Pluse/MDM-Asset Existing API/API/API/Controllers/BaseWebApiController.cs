using BusinessIntelligence.MyProvider.Data;
using Microsoft.AspNetCore.Mvc;
using System;

namespace API.Controllers
{
    public class BaseWebApiController : Controller
    {
        public const int ErrorStatusCode = 350;

        public BaseWebApiController()
        {
        }

        protected CommandResponse<T> ExecuteGeneric<T>(Func<T> action, string userFriendlyError = null)
        {
            var response = new CommandResponse<T>();
            try
            {
                var result = action();
                response.Data = result;
            }
            catch (AggregateException exceptions)
            {
                foreach (var exception in exceptions.InnerExceptions)
                {
                    //_logger.LogError("Execute", exception.Message, exception);
                    response.Status = ErrorStatusCode;
                    response.Message += exception.Message + Environment.NewLine;
                }
                response.Message = userFriendlyError ?? response.Message;
            }
            catch (Exception exception)
            {
                response.Status = ErrorStatusCode;
                response.Message = userFriendlyError ?? exception.Message;
            }
            return response;
        }

        protected CommandResponse Execute<T>(Func<T> action, string userFriendlyError = null)
        {
            var response = new CommandResponse();
            try
            {
                var result = action();
                response.Data = result;
            }
            catch (AggregateException exceptions)
            {
                foreach (var exception in exceptions.InnerExceptions)
                {
                    //_logger.LogError("Execute", exception.Message, exception);
                    response.Status = ErrorStatusCode;
                    response.Message += exception.Message + Environment.NewLine;
                }
                response.Message = userFriendlyError ?? response.Message;
            }
            catch (Exception exception)
            {
                //_logger.LogError("Execute", exception.Message, exception);
                response.Status = ErrorStatusCode;
                response.Message = userFriendlyError ?? exception.Message;
            }
            return response;
        }

        protected CommandResponse Execute(Action action, string userFriendlyError = null)
        {
            var response = new CommandResponse();
            try
            {
                BeginDebug(response);
                action();
            }
            catch (AggregateException exceptions)
            {
                foreach (var exception in exceptions.InnerExceptions)
                {
                    //_logger.LogError("Execute", exception.Message, exception);
                    response.Status = ErrorStatusCode;
                    response.Message += exception.Message + Environment.NewLine;
                }
                response.Message = userFriendlyError ?? response.Message;
            }
            catch (Exception exception)
            {
                //_logger.LogError("Execute", exception.Message, exception);
                response.Status = ErrorStatusCode;
                response.Message = userFriendlyError ?? exception.Message;
            }
            return response;
        }

        protected CommandResponse ExecuteWithRedirect(Action action, string redirectUrl)
        {
            var response = new CommandResponse();
            try
            {
                BeginDebug(response);
                action();
              //HttpContext.Current.Response.Redirect(redirectUrl, true);
            }
            catch (AggregateException exceptions)
            {
                foreach (var exception in exceptions.InnerExceptions)
                {
                    //_logger.LogError("Execute", exception.Message, exception);
                    response.Status = ErrorStatusCode;
                    response.Message += exception.Message + Environment.NewLine;
                }
            }
            catch (Exception exception)
            {
                //_logger.LogError("ExecuteWithRedirect", exception.Message, exception);
                response.Status = ErrorStatusCode;
                response.Message = exception.Message;
            }
            return response;
        }

        [Obsolete("This should not be used")]
        protected void BeginDebug(CommandResponse command)
        {
            //if (Request.Headers.TryGetValues("__DebugLevel", out var values))
            //{
            //    foreach (var val in values)
            //    {
            //        if (Enum.TryParse(val, out DebugLevel debugLevel))
            //        {

            //        }
            //    }
            //}
        }
    }
}