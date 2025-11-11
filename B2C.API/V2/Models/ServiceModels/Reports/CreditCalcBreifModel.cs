namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CreditCalcBreifModel
    {
        /// <summary>
        /// Желаемый срок кредита
        /// </summary>
        public int CreditPeriod { get; set; }
        /// <summary>
        /// Среднемесячный доход
        /// </summary>
        public decimal IncomeAmount { get; set; }
        /// <summary>
        /// Доступная сумма кредита
        /// </summary>
        public decimal? CreditCalcResult { get; set; }
    }
}