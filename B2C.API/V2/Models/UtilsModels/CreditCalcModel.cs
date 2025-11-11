using System.ComponentModel.DataAnnotations;

namespace B2C.API.V2.Models.UtilsModels
{
    public class CreditCalcModel
    {
        /// <summary>
        /// Срок кредита, мес. (1 - 250)
        /// </summary>
        [Required]
        [Range(1, 250)]
        public int CreditPeriod { get; set; }

        /// <summary>
        /// Ежемесячный доход (15000 - 1000000)
        /// </summary>
        [Required]
        [Range(15000, 1000000)]
        public decimal IncomeAmount { get; set; }
    }
}