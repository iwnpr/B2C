namespace B2C.API.V1.Models.ServiceModels.Reports
{
    public class OverdueModel
    {
        /// <summary>
        /// Период просрочки: 
        /// - 1 - от 1 до 30 дней
        /// - 2 - oт 31 до 60 дней
        /// - 3 - oт 61 до 90 дней
        /// - 4 - oт 91 до 120 дней
        /// - 5 - более 120 дней
        /// </summary>
        public int Type { get; set; }
        /// <summary>
        /// Количество просрочек
        /// </summary>
        public int Count { get; set; }
    }
}