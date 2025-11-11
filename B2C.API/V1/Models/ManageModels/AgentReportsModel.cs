using System;
using System.Collections.Generic;

namespace B2C.API.V1.Models.ManageModels
{
    public class AgentReportsModel
    {
        /// <summary>
        /// ID отчета
        /// </summary>
        public long ReportId { get; set; }
        /// <summary>
        /// Наименование агента, выдавшего отчет
        /// </summary>
        public string AgentName { get; set; }
        /// <summary>
        /// Дата отчета
        /// </summary>
        public DateTime ReportDate { get; set; }
        /// <summary>
        /// Список отчетов
        /// </summary>
        public AgentReportModel[] Reports { get; set; } 
    }
}