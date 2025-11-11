using System;
using System.Collections.Generic;

namespace B2C.API.V1.Models.ServiceModels.Reports
{
    public class AlertBreifModel
    {
        public DateTimeOffset Date { get; set; }
        public string ShortDescription { get; set; }
        public string LongDescription { get; set; }
    }
}