using System;
using System.Collections.Generic;
using System.Linq;
using ReceiptFlow.Models;
using ReceiptFlow.Parsers;

namespace ReceiptFlow.Services
{
    /// <summary>
    /// Сервис для автоматического выбора и использования парсеров
    /// </summary>
    public class ReceiptParserService
    {
        private readonly List<IReceiptParser> _parsers;

        public ReceiptParserService()
        {
            // Регистрируем все доступные парсеры в порядке приоритета
            // Более специфичные парсеры должны быть первыми
            _parsers = new List<IReceiptParser>
            {
                new FixPriceReceiptParser(), // Сначала проверяем специфичные чеки
                new LentaReceiptParser()     // Затем общие
            };
        }

        /// <summary>
        /// Автоматически определяет подходящий парсер и парсит чек
        /// </summary>
        public Receipt ParseReceipt(string receiptText)
        {
            Console.WriteLine("🔍 Ищу подходящий парсер...");

            // Сначала получаем все подходящие парсеры
            var suitableParsers = _parsers.Where(parser => parser.CanParse(receiptText)).ToList();

            if (suitableParsers.Count > 0)
            {
                // Если нашли несколько подходящих, выводим информацию
                if (suitableParsers.Count > 1)
                {
                    Console.WriteLine($"⚠️  Найдено несколько подходящих парсеров: {string.Join(", ", suitableParsers.Select(p => p.GetType().Name))}");
                    Console.WriteLine($"✅ Выбираю первый: {suitableParsers[0].GetType().Name}");
                }
                else
                {
                    Console.WriteLine($"✅ Найден парсер: {suitableParsers[0].GetType().Name}");
                }

                return suitableParsers[0].Parse(receiptText);
            }

            Console.WriteLine("❌ Не найден подходящий парсер для этого чека");
            Console.WriteLine("ℹ️  Доступные парсеры:");
            foreach (var parser in _parsers)
            {
                Console.WriteLine($"   - {parser.GetType().Name}");
            }
            return null;
        }

        /// <summary>
        /// Показывает все доступные парсеры
        /// </summary>
        public void ListAvailableParsers()
        {
            Console.WriteLine("📋 Доступные парсеры:");
            foreach (var parser in _parsers)
            {
                Console.WriteLine($"   - {parser.GetType().Name}");
            }
        }

        /// <summary>
        /// Тестирует все парсеры на чеке и показывает результаты
        /// </summary>
        public void TestAllParsers(string receiptText, string receiptName = "чек")
        {
            Console.WriteLine($"🧪 ТЕСТИРУЮ ВСЕ ПАРСЕРЫ НА: {receiptName}");
            Console.WriteLine(new string('─', 50));

            foreach (var parser in _parsers)
            {
                Console.WriteLine($"\n🔍 Тестирую {parser.GetType().Name}:");
                bool canParse = parser.CanParse(receiptText);
                Console.WriteLine($"   Может обработать: {(canParse ? "✅ ДА" : "❌ НЕТ")}");

                if (canParse)
                {
                    try
                    {
                        var receipt = parser.Parse(receiptText);
                        Console.WriteLine($"   Результат: {(receipt != null && receipt.Items.Count > 0 ? $"✅ УСПЕХ ({receipt.Items.Count} товаров)" : "❌ НЕ УДАЛОСЬ")}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"   Ошибка при парсинге: {ex.Message}");
                    }
                }
            }

            Console.WriteLine(new string('─', 50));
        }
    }
}