namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CurrentDebitModel
    {
        /// <summary>
        /// Валюта
        /// </summary>
        public string Currenсy { get; set; }
        /// <summary>
        /// Сумма долга
        /// </summary>
        public decimal Amount { get; set; }
        /// <summary>
        /// Ежемесячный платеж
        /// </summary>
        public decimal Monthly { get; set; }
    }
}