namespace B2C.API.V1.Models.ServiceModels.Reports
{
    public class CreditScoreShortBreifModel
    {
        /// <summary>
        /// Значение скоринга 
        /// </summary>
        public int? Score { get; set; }
        /// <summary>
        /// Заголовок - расшифровка
        /// </summary>
        public string Title { get; set; }
    }
}