using ReceiptFlow.Models;

namespace ReceiptFlow.Parsers
{
    /// <summary>
    /// Контракт для всех парсеров чеков
    /// </summary>
    public interface IReceiptParser
    {
        /// <summary>
        /// Парсит текст чека и возвращает объект Receipt
        /// </summary>
        Receipt Parse(string receiptText);

        /// <summary>
        /// Проверяет, может ли этот парсер обработать данный текст
        /// </summary>
        bool CanParse(string receiptText);
    }
}