using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class WhatsAppIntegration
    {
        public class WhatsAppPayload
        {
            public List<WhatsAppMessage> messages { get; set; }
            public string responseType { get; set; }
        }

        public class WhatsAppMessage
        {
            public string sender { get; set; }
            public string to { get; set; }
            public string messageId { get; set; }
            public string transactionId { get; set; }
            public string channel { get; set; }
            public string callbackDlrUrl { get; set; }
            public string type { get; set; }
            public WhatsAppTemplate template { get; set; }
        }

        public class WhatsAppTemplate
        {
            public string templateId { get; set; }
            public string langCode { get; set; }
            public List<TemplateBodyItem> body { get; set; }  // Dynamic list of items
        }

        public class TemplateBodyItem
        {
            public string type { get; set; }  // "text" or other types
            public string text { get; set; }  // The actual content
        }
    }
}
