namespace B2C.API.V2.Models.ServiceModels.Reports
{
    public class CcchShortBreifModel
    {
        /// <summary>
        /// Статус состояния запроса (0,1,2, 101)
        /// </summary>
        public int RequestStatus { get; set; }

        /// <summary>
        /// Название статуса ("Обработка", "Выполнено", "Предупреждение", "Ошибка")
        /// </summary>
        public string StatusTitle { get; set; }
        /// <summary>
        /// Тип запроса ("AnnulCode", "ChangeCode", "InquiryBKI", "ProvisionalCode")
        /// </summary>
        public string RequestType { get; set; }
    }
}