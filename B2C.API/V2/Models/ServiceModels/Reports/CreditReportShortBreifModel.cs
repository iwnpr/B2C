namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CreditReportShortBreifModel
    {
        /// <summary>
        /// Кредитный рейтинг (светофор)
        /// </summary>
        public string Rating { get; set; }
        /// <summary>
        /// Наличие у пользователя просрочек по платежам
        /// </summary>
        public bool? CurrentOverdueDebit { get; set; }
        /// <summary>
        /// Текущая задолженность по валютам
        /// </summary>
        public CurrentDebitModel[] CurrentDebit { get; set; }
        /// <summary>
        /// Количество запросов по клиенту
        /// </summary>
        public int? RequestsCount { get; set; }
        /// <summary>
        /// Отчет платный, бесплатный или получен по акции
        /// </summary>
        public ReportPaymentStatus ReportPaymentStatus { get; set; }

    }
}