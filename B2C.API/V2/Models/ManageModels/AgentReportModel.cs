using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V2.Models.ManageModels
{
    public class AgentReportModel
    {
        /// <summary>
        /// ID агентского отчета
        /// </summary>
        public short id { get; set; }

        /// <summary>
        /// Описание агентского отчета
        /// </summary>
        public string description { get; set; }
    }
}
