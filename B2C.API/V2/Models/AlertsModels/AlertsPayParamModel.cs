namespace B2C.API.V2.Models.AlertsModels
{
    /// <summary>
    /// Виды (сроки) подписки (варианты оплаты).
    /// </summary>
    public class AlertsPayParamModel
    {
        /// <summary>
        /// Название
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// Описание
        /// </summary>
        public string Description { get; set; }
        /// <summary>
        /// Цена
        /// </summary>
        public int? Cost { get; set; }
        /// <summary>
        /// Старая цена
        /// </summary>
        public int? OldCost { get; set; }
    }
}