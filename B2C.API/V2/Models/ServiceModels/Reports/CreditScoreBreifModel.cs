namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CreditScoreBreifModel
    {
        /*
        public int? Score { get; set; }
        public string ScoreDescription { get; set; }
        */
        /// <summary>
        /// Значение скоринга 
        /// </summary>
        public int? Score { get; set; }
        /// <summary>
        /// Заголовок
        /// </summary>
        public string Title { get; set; }
        /// <summary>
        /// Краткое описание
        /// </summary>
        public string ShortDescription { get; set; }
        /// <summary>
        /// Полное описание
        /// </summary>
        public string FullDescription { get; set; }
        /// <summary>
        /// Наличие - отсутствие в интерфейсе кнопки "Получить Кредит"
        /// </summary>
        public bool? GetCreditBtn { get; set; }
        /// <summary>
        /// Рекомендации клиенту на основании скоринга
        /// </summary>
        public string ScoreRecommendation { get; set; }
    }
}