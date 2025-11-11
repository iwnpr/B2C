namespace B2C.API.V1.Models.ServiceModels.Subscriptions
{
    /// <summary>
    /// Виды (сроки) подписки (варианты оплаты).
    /// </summary>
    public class PayParamModel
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
        /// Цена подписки
        /// </summary>
        public int? Cost { get; set; }
        /// <summary>
        /// Старая цена подписки
        /// </summary>
        public int? OldCost { get; set; }
    }
}