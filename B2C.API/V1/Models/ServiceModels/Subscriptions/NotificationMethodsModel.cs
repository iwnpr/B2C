namespace B2C.API.V1.Models.ServiceModels.Subscriptions
{
    /// <summary>
    /// Каналы оповещения клиента
    /// </summary>
    public class NotificationMethodsModel
    {   /// <summary>
        /// SMS - true - доступно, false - недоступно
        /// </summary>
        public bool Sms { get; set; }
        /// <summary>
        /// E-mail - true - доступно, false - недоступно
        /// </summary>
        public bool Email { get; set; }
        /// <summary>
        /// Push - true - доступно, false - недоступно 
        /// </summary>
        public bool Push { get; set; }
    }
}