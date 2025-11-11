using System;
using System.Collections.Generic;

namespace Domain.Models
{
    public class TdServicesAsyncLog
    {
        public Guid Guid { get; set; }
        public short ServiceId { get; set; }
        public long UserId { get; set; }
        public string ResultType { get; set; }
        public string ResultValue { get; set; }
        public DateTime Inserted { get; set; }
        public string ServiceName { get; set; }
        public long? TicketId { get; set; }
        public string InputData { get; set; }
        public int TimeOut { get; set; }
        public string ErrMessage { get; set; }
    }
}
