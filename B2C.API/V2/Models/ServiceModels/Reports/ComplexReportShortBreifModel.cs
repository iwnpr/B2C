namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class ComplexReportShortBreifModel
    {
        /// <summary>
        /// Статус запроса - 1(3) - готово (можно скачать), 101(-1) - ошибка 
        /// </summary>
        public short Status { get; set; }
        /// <summary>
        /// Краткое описание статуса
        /// </summary>
        public string StatusTitle { get; set; }
    }
}