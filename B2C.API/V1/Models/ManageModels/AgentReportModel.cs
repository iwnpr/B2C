using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace B2C.API.V1.Models.ManageModels
{
    public class AgentReportModel
    {
        /// <summary>
        /// ID агентского отчета
        /// </summary>
        public short Id { get; set; }

        /// <summary>
        /// Описание агентского отчета
        /// </summary>
        public string Description { get; set; }
    }
}
