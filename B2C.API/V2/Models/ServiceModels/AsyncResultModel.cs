using System;

namespace B2C.API.V2.Models.ServiceModels
{
    public class AsyncResultModel
    {
        //public Guid Guid { get; set; }
        //public short ServiceId { get; set; }
        //public long UserId { get; set; }
        //public bool Status { get; set; }
        public string ResultType { get; set; }
        public string ResultValue { get; set; }
        public DateTime Started { get; set; }
    }
}