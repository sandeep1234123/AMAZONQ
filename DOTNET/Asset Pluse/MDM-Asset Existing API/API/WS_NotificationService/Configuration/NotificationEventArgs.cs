using System;

namespace WS_NotificationService
{
    public class NotificationEventArgs : EventArgs
    {
        public string EventName { get; set; }
        public object EventData { get; set; }
    }
}
