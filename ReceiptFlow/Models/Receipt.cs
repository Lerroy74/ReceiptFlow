using System;
using System.Collections.Generic;

namespace ReceiptFlow.Models
{
    /// <summary>
    /// Представляет кассовый чек с покупками
    /// </summary>
    public class Receipt
    {
        public int Id { get; set; }
        public string ShopName { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; }
        public decimal Discount { get; set; }
        public List<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();

        /// <summary>
        /// Проверяет, является ли чек валидным (имеет основные данные)
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(ShopName) && TotalAmount > 0 && Items.Count > 0;
        }
    }
           
}