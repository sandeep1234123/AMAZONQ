using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Notifications
{
    public interface ISmsNotifier
    {
        string SendOtp(SmsObject smsObject, string consumerNumber = null);
        string SendOtp(string otpFor, int validityTimeInMins, string mobileNumber = null, string consumerNumber = null);
        bool SendSms(string sender, string textMessage, string[] targets, SmsTimings priority = SmsTimings.Delayed);
        bool SendSms(string sender, string textMessage, string target, SmsTimings priority = SmsTimings.Delayed);
    }
    public class SmsObject
    {
        public string otpFor { get; set; }
        public int validityTimeInMins { get; set; }
        public string mobileNumber { get; set; }

    }
}
