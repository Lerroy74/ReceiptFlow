namespace ReceiptFlow.Models
{
    /// <summary>
    /// Представляет один товар в чеке
    /// </summary>
    public class PurchaseItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Quantity { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }          // Цена за единицу ДО скидки
        public decimal Sum { get; set; }            // Сумма ПОСЛЕ скидки
        public decimal Discount { get; set; }       // Скидка на этот товар

        // Связь с чеком
        public int ReceiptId { get; set; }
        public Receipt Receipt { get; set; }

        /// <summary>
        /// Вычисляет цену за единицу после скидки
        /// </summary>
        public decimal GetPriceAfterDiscount()
        {
            return Quantity > 0 ? Sum / Quantity : 0;
        }

        /// <summary>
        /// Вычисляет размер скидки в процентах
        /// </summary>
        public decimal GetDiscountPercentage()
        {
            var totalBeforeDiscount = Price * Quantity;
            return totalBeforeDiscount > 0 ? (Discount / totalBeforeDiscount) * 100 : 0;
        }
    }
}