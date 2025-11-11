namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CreditReportBreifModel:CreditReportShortBreifModel
    {
        /// <summary>
        /// Общее количество кредитов
        /// </summary>
        public int TotalCreditsCount { get; set; }

        /// <summary>
        /// Количество открытых кредитов
        /// </summary>
        public int OpenCreditsCount { get; set; }

        /*
        /// <summary>
        /// Текущая задолженность по валютам
        /// </summary>
        public CurrentDebitModel[] CurrentDebit { get; set; }
        */
        /// <summary>
        /// Общее количество просрочек по типам
        /// </summary>
        public  OverdueModel[] TotalOverdueDebits { get; set; }

        /// <summary>
        /// Текущее количество просрочек по типам
        /// </summary>
        public OverdueModel[] CurrentOverdueDebits { get; set; }
        /*
        /// <summary>
        /// Количество запросов по клиенту
        /// </summary>
        public int? RequestsCount { get; set; }
        */
        /// <summary>
        /// Количество запрашивающих организаций
        /// </summary>
        public int? RequestorCount { get; set; }
    }
}