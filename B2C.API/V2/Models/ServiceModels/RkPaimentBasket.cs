using System.Collections.Generic;

namespace B2C.API.V2.Models.ServiceModels
{
    public class RkPaimentBasket
    {
        public string sno { get; set; }
        public List<BasketLine> items = new List<BasketLine>();
    }

    public class BasketLine
    {
        /// <summary>
        /// Название товара 
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// Количество
        /// </summary>
        public int quantity { get; set; }

        /// <summary>
        /// Цена
        /// </summary>
        public int sum { get; set; }

        public string payment_method { get; set; }
        public string payment_object { get; set; }
        public string tax { get; set; }
    }
}