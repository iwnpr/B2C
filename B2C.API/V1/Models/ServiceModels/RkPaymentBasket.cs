using System.Collections.Generic;

namespace B2C.API.V1.Models.ServiceModels
{

    public class RkPaymentBasket
    {
        public string Sno { get; set; }
        public List<BasketLine> items = new List<BasketLine>();
    }

    public class BasketLine
    {
        /// <summary>
        /// Название товара 
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Количество
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Цена
        /// </summary>
        public int Sum { get; set; }

        public string PaymentMethod { get; set; }
        public string PaymentObject { get; set; }
        public string Tax { get; set; }
    }
}