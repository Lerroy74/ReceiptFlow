using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ReceiptFlow.Models;

namespace ReceiptFlow.Parsers
{
    /// <summary>
    /// Парсер для чеков Бэст Прайс (Best Price)
    /// </summary>
    public class FixPriceReceiptParser : IReceiptParser
    {
        public bool CanParse(string receiptText)
        {
            return receiptText.Contains("ООО \"Бэст Прайс\"") ||
                   receiptText.Contains("Бэст Прайс") ||
                   receiptText.Contains("Best Price") ||
                   (receiptText.Contains("Магазин №") && receiptText.Contains("Кассовый чек. Приход"));
        }

        public Receipt Parse(string receiptText)
        {
            var receipt = new Receipt();
            var lines = GetCleanLines(receiptText);

            // Устанавливаем магазин
            receipt.ShopName = "Бэст Прайс";

            // Парсим основные данные
            ParseBasicInfo(receipt, lines);

            // Парсим товары
            ParseProducts(receipt, lines);

            return receipt;
        }

        private List<string> GetCleanLines(string text)
        {
            return text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                      .Select(line => line.Trim())
                      .Where(line => !string.IsNullOrWhiteSpace(line))
                      .ToList();
        }

        private void ParseBasicInfo(Receipt receipt, List<string> lines)
        {
            foreach (var line in lines)
            {
                // Парсим дату и время (формат: "17.11.2025 15:38")
                if (line.Length == 16 && line.Contains(".") && line.Contains(":"))
                {
                    if (DateTime.TryParseExact(line, "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    {
                        receipt.PurchaseDate = date;
                        Console.WriteLine($"📅 Дата и время: {receipt.PurchaseDate:dd.MM.yyyy HH:mm}");
                    }
                }

                // Парсим общую сумму
                if (line.StartsWith("ИТОГО:"))
                {
                    var sumPart = line.Substring("ИТОГО:".Length).Trim();
                    receipt.TotalAmount = ExtractDecimal(sumPart);
                    Console.WriteLine($"💰 Общая сумма: {receipt.TotalAmount}");
                }

                // Парсим способ оплаты
                if (line.StartsWith("Безналичными"))
                {
                    receipt.PaymentMethod = "БЕЗНАЛИЧНЫМИ";
                    Console.WriteLine($"💳 Способ оплаты: {receipt.PaymentMethod}");
                }

                // В этом чеке нет общей скидки по карте
                receipt.Discount = 0;
            }

            // Если дату не нашли в основном формате, ищем альтернативно
            if (receipt.PurchaseDate == DateTime.MinValue)
            {
                foreach (var line in lines)
                {
                    if (line.Length >= 8 && line.Contains(".") && !line.Contains(":") && DateTime.TryParseExact(line, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    {
                        receipt.PurchaseDate = date;
                        Console.WriteLine($"📅 Дата (альт): {receipt.PurchaseDate:dd.MM.yyyy}");
                        break;
                    }
                }
            }
        }

        private void ParseProducts(Receipt receipt, List<string> lines)
        {
            bool inProductsSection = false;

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];

                // Начинаем секцию товаров после заголовка таблицы
                if (line.Contains("№") && line.Contains("Наименование") && line.Contains("Цена за ед.") && line.Contains("Кол.") && line.Contains("Сумма"))
                {
                    inProductsSection = true;
                    Console.WriteLine("📋 Найдена таблица товаров");
                    continue;
                }

                // Заканчиваем секцию товаров когда находим "ИТОГО"
                if (line.StartsWith("ИТОГО:") || line.StartsWith("СУММА НДС"))
                {
                    inProductsSection = false;
                }

                if (inProductsSection)
                {
                    // Пропускаем пустые строки и служебные строки
                    if (string.IsNullOrWhiteSpace(line) ||
                        line.StartsWith("Товар") ||
                        line.StartsWith("Полный расчет") ||
                        line.StartsWith("НДС"))
                    {
                        continue;
                    }

                    // Если строка начинается с цифры и точки - это товар
                    if (IsProductLine(line))
                    {
                        var item = ParseProductLine(line);
                        if (item != null)
                        {
                            receipt.Items.Add(item);
                            Console.WriteLine($"✅ Товар: {item.Name} - {item.Quantity} × {item.Price} = {item.Sum}");
                        }
                    }
                }
            }
        }

        private PurchaseItem ParseProductLine(string line)
        {
            try
            {
                Console.WriteLine($"🔍 Анализируем строку товара: '{line}'");

                // В формате Бэст Прайс: "1. Т/бум.PAPIA SILK EDITION... 320.00 1 320.00"
                // Разбиваем по табуляциям - это ключевое отличие!
                var parts = line.Split(new[] { '\t' }, StringSplitOptions.RemoveEmptyEntries);

                Console.WriteLine($"   Частей найдено: {parts.Length}");
                for (int i = 0; i < parts.Length; i++)
                {
                    Console.WriteLine($"   [{i}]: '{parts[i].Trim()}'");
                }

                // В формате Бэст Прайс должно быть 5 колонок:
                // [0]: № (1.)
                // [1]: Наименование (Т/бум.PAPIA SILK EDITION 3сл.16рул.WR)
                // [2]: Цена за ед. (320.00)
                // [3]: Кол. (1)
                // [4]: Сумма (320.00)

                if (parts.Length >= 5)
                {
                    var item = new PurchaseItem();

                    // Извлекаем данные из соответствующих колонок
                    item.Name = parts[1].Trim();                    // Наименование
                    item.Price = ExtractDecimal(parts[2].Trim());   // Цена за ед.
                    item.Quantity = ExtractDecimal(parts[3].Trim()); // Кол.
                    item.Sum = ExtractDecimal(parts[4].Trim());     // Сумма

                    // В Бэст Прайс скидок нет
                    item.Discount = 0;
                    item.Unit = "шт";

                    Console.WriteLine($"   ✅ Результат: {item.Name}");
                    Console.WriteLine($"       Цена: {item.Price}, Количество: {item.Quantity}, Сумма: {item.Sum}");

                    // Проверка правильности
                    decimal expectedSum = item.Price * item.Quantity;
                    if (Math.Abs(expectedSum - item.Sum) > 0.01m)
                    {
                        Console.WriteLine($"   ⚠️  Внимание: расчет не сходится! {item.Price} × {item.Quantity} = {expectedSum}, а в чеке {item.Sum}");
                        // Автокоррекция
                        item.Sum = expectedSum;
                        Console.WriteLine($"   🔧 Исправлено: сумма установлена в {expectedSum}");
                    }
                    else
                    {
                        Console.WriteLine($"   ✅ Расчет сходится!");
                    }

                    return item;
                }
                else
                {
                    Console.WriteLine($"   ❌ Недостаточно колонок для парсинга: {parts.Length}");

                    // Альтернативный метод: ищем числа в строке
                    return ParseProductLineAlternative(line);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка парсинга товара: {ex.Message}");
                return ParseProductLineAlternative(line);
            }
        }

        private PurchaseItem ParseProductLineAlternative(string line)
        {
            try
            {
                Console.WriteLine("   🔄 Пробую альтернативный метод парсинга...");

                // Альтернативный метод: ищем последние 3 числа в строке
                var allParts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                var numbers = new List<decimal>();
                var numberIndices = new List<int>();

                for (int i = 0; i < allParts.Length; i++)
                {
                    // Пропускаем номер товара (формат "1.", "2." и т.д.)
                    if (allParts[i].EndsWith(".") && allParts[i].Length <= 3)
                        continue;

                    if (decimal.TryParse(allParts[i], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal number))
                    {
                        numbers.Add(number);
                        numberIndices.Add(i);
                    }
                }

                if (numbers.Count >= 3)
                {
                    var item = new PurchaseItem();

                    // Берем последние 3 числа в правильном порядке
                    item.Price = numbers[numbers.Count - 3];    // Цена
                    item.Quantity = numbers[numbers.Count - 2]; // Количество
                    item.Sum = numbers[numbers.Count - 1];      // Сумма

                    // Название - все до первого числа из этих трех
                    int firstNameIndex = numberIndices[numberIndices.Count - 3];
                    var nameParts = new List<string>();
                    for (int i = 0; i < firstNameIndex; i++)
                    {
                        if (!allParts[i].EndsWith(".") || allParts[i].Length > 3) // Пропускаем только номера товаров
                        {
                            nameParts.Add(allParts[i]);
                        }
                    }

                    item.Name = string.Join(" ", nameParts).Trim();
                    item.Discount = 0;
                    item.Unit = "шт";

                    Console.WriteLine($"   ✅ Альтернативный результат: {item.Name}");
                    Console.WriteLine($"       Цена: {item.Price}, Количество: {item.Quantity}, Сумма: {item.Sum}");

                    return item;
                }

                Console.WriteLine($"   ❌ Альтернативный метод тоже не сработал");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка в альтернативном методе: {ex.Message}");
                return null;
            }
        }

        private string ExtractProductNameAlternative(string line)
        {
            // Альтернативный метод извлечения названия
            // Убираем начальный номер "1." и конечные числа
            var cleanLine = line.Trim();

            // Пропускаем номер товара (формат "1.", "2.", и т.д.)
            int dotIndex = cleanLine.IndexOf('.');
            if (dotIndex >= 0 && dotIndex < cleanLine.Length - 1)
            {
                cleanLine = cleanLine.Substring(dotIndex + 1).Trim();
            }

            // Убираем числовые значения с конца
            var parts = cleanLine.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var nameParts = new List<string>();

            foreach (var part in parts)
            {
                if (!decimal.TryParse(part, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                {
                    nameParts.Add(part);
                }
            }

            return string.Join(" ", nameParts).Trim();
        }

        private bool IsProductLine(string line)
        {
            // Строка товара начинается с цифры и точки
            return line.Trim().StartsWith("1.") ||
                   line.Trim().StartsWith("2.") ||
                   line.Trim().StartsWith("3.") ||
                   line.Trim().StartsWith("4.") ||
                   line.Trim().StartsWith("5.") ||
                   line.Trim().StartsWith("6.") ||
                   line.Trim().StartsWith("7.") ||
                   line.Trim().StartsWith("8.") ||
                   line.Trim().StartsWith("9.");
        }

        private decimal ExtractDecimal(string input)
        {
            try
            {
                var normalized = input.Replace(',', '.');
                var numberStr = new string(normalized
                    .SkipWhile(c => !char.IsDigit(c))
                    .TakeWhile(c => char.IsDigit(c) || c == '.')
                    .ToArray());

                if (decimal.TryParse(numberStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
                {
                    return result;
                }
            }
            catch
            {
                // Игнорируем ошибки
            }
            return 0;
        }
    }
}