using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ReceiptFlow.Models;

namespace ReceiptFlow.Parsers
{
    public class LentaReceiptParser : IReceiptParser
    {
        public bool CanParse(string receiptText)
        {
            return receiptText.Contains("ЛЕНТА") ||
                   receiptText.Contains("по карте Лenta") ||
                   receiptText.Contains("Кассовый чек");
        }

        public Receipt Parse(string receiptText)
        {
            var receipt = new Receipt();
            var lines = GetCleanLines(receiptText);

            // Устанавливаем магазин
            receipt.ShopName = "Лента";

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
                // Парсим общую сумму
                if (line.StartsWith("Итого к оплате"))
                {
                    var sumPart = line.Substring("Итого к оплате".Length).Trim();
                    receipt.TotalAmount = ExtractDecimal(sumPart);
                    Console.WriteLine($"💰 Общая сумма: '{sumPart}' -> {receipt.TotalAmount}");
                }

                // Парсим способ оплаты
                if (line.StartsWith("БЕЗНАЛИЧНЫМИ") || line.StartsWith("НАЛИЧНЫМИ"))
                {
                    receipt.PaymentMethod = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
                    Console.WriteLine($"💳 Способ оплаты: {receipt.PaymentMethod}");
                }

                // Парсим скидку - ИСПРАВЛЕННАЯ ВЕРСИЯ
                if (line.Contains("Ваша скидка по карте Лента"))
                {
                    // Ищем число в этой строке или следующей
                    var discountLine = line;
                    var lineIndex = lines.IndexOf(line);

                    // Если в этой строке нет числа, проверяем следующую
                    if (!ContainsDecimalNumber(discountLine) && lineIndex + 1 < lines.Count)
                    {
                        discountLine = lines[lineIndex + 1];
                    }

                    receipt.Discount = ExtractDecimal(discountLine);
                    Console.WriteLine($"🎫 Общая скидка по карте: {receipt.Discount}");
                }

                // Парсим дату
                if (line.StartsWith("По состоянию на"))
                {
                    var datePart = line.Substring("По состоянию на".Length).Trim();
                    if (DateTime.TryParseExact(datePart, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    {
                        receipt.PurchaseDate = date;
                        Console.WriteLine($"📅 Дата: {receipt.PurchaseDate:dd.MM.yyyy}");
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

                // Начинаем секцию товаров после заголовка
                if (line.Contains("Код") && line.Contains("НДС") && line.Contains("Цена"))
                {
                    inProductsSection = true;
                    continue;
                }

                // Заканчиваем секцию товаров когда находим "Итого"
                if (line.StartsWith("Итого к оплате"))
                {
                    inProductsSection = false;
                }

                if (inProductsSection)
                {
                    // Пропускаем служебные строки
                    if (line.StartsWith("Признак способа расчета") ||
                        string.IsNullOrWhiteSpace(line) ||
                        IsProductHeaderLine(line))
                    {
                        continue;
                    }

                    // Если это строка с числами - это товар
                    if (IsProductDataLine(line))
                    {
                        // Название товара - это ПРЕДЫДУЩАЯ строка
                        if (i > 0)
                        {
                            var productName = lines[i - 1].Trim();

                            // Проверяем, что это действительно название товара
                            if (!string.IsNullOrEmpty(productName) &&
                                !productName.StartsWith("Признак") &&
                                !IsProductDataLine(productName) &&
                                !IsProductHeaderLine(productName))
                            {
                                var item = ParseProductLine(line, productName);
                                if (item != null)
                                {
                                    receipt.Items.Add(item);
                                }
                            }
                        }
                    }
                }
            }
        }

        private PurchaseItem ParseProductLine(string line, string productName)
        {
            try
            {
                // РАЗБИВАЕМ СТРОКУ ПО ТАБУЛЯЦИЯМ И ПРОБЕЛАМ
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                Console.WriteLine($"\n🔍 Анализируем товар: '{productName}'");
                Console.WriteLine($"   Сырая строка: '{line}'");

                // ИЗВЛЕКАЕМ ВСЕ ЧИСЛА ИЗ СТРОКИ
                var numbers = new List<decimal>();
                var stringParts = new List<string>();

                foreach (var part in parts)
                {
                    var cleanPart = part.Trim();
                    if (decimal.TryParse(cleanPart, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal number))
                    {
                        numbers.Add(number);
                        Console.WriteLine($"   📊 Число: {number}");
                    }
                    else
                    {
                        stringParts.Add(cleanPart);
                        Console.WriteLine($"   📝 Текст: '{cleanPart}'");
                    }
                }

                // ВРЕМЕННАЯ ДИАГНОСТИКА - покажи мне полную структуру
                Console.WriteLine($"   🧪 ПОЛНАЯ СТРУКТУРА ЧИСЕЛ:");
                for (int i = 0; i < numbers.Count; i++)
                {
                    Console.WriteLine($"      numbers[{i}] = {numbers[i]}");
                }

                // СОЗДАЕМ ОБЪЕКТ ТОВАРА
                var item = new PurchaseItem
                {
                    Name = productName
                };

                // ЛОГИКА ДЛЯ ФОРМАТА ЛЕНТЫ:
                // numbers[0]=НДС, [1]=Цена, [2]=Кол-во, [3]=Скидка, [4]=Сумма
                if (numbers.Count >= 5)
                {
                    // Теперь у нас 5 чисел, распределяем правильно:
                    item.Price = numbers[1];          // Второе число - Цена ДО скидки (7.89)
                    item.Quantity = numbers[2];       // Третье число - Количество (1.0)
                    item.Discount = numbers[3];       // Четвертое число - Скидка на товар (0.4)
                    item.Sum = numbers[4];            // Пятое число - Сумма ПОСЛЕ скидки (7.49)

                    // Единица измерения
                    item.Unit = stringParts.FirstOrDefault(p => p == "шт" || p == "кг") ?? "шт";

                    Console.WriteLine($"   ✅ Результат:");
                    Console.WriteLine($"      Цена до скидки: {item.Price}");
                    Console.WriteLine($"      Количество: {item.Quantity} {item.Unit}");
                    Console.WriteLine($"      Скидка на товар: {item.Discount}");
                    Console.WriteLine($"      Итоговая сумма: {item.Sum}");
                    Console.WriteLine($"      Цена после скидки: {item.GetPriceAfterDiscount():F2}");
                    Console.WriteLine($"      Процент скидки: {item.GetDiscountPercentage():F1}%");

                    // ПРОВЕРКА: Цена × Количество - Скидка = Сумма
                    decimal priceBeforeDiscount = item.Price * item.Quantity;
                    decimal expectedSum = priceBeforeDiscount - item.Discount;
                    Console.WriteLine($"   🧮 Проверка: ({item.Price} × {item.Quantity}) - {item.Discount} = {expectedSum} (должно быть {item.Sum})");

                    if (Math.Abs(expectedSum - item.Sum) > 0.01m)
                    {
                        Console.WriteLine($"   ⚠️  Внимание: расчет не сходится!");
                        // Автокоррекция: используем вычисленную сумму
                        item.Sum = expectedSum;
                        Console.WriteLine($"   🔧 Автокоррекция: сумма установлена в {expectedSum}");
                    }
                    else
                    {
                        Console.WriteLine($"   ✅ Расчет идеально сходится!");
                    }
                }
                else
                {
                    Console.WriteLine($"   ❌ Недостаточно чисел для парсинга: {numbers.Count}");
                    return null;
                }

                return item;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка парсинга товара '{productName}': {ex.Message}");
                return null;
            }
        }

        private bool IsProductHeaderLine(string line)
        {
            return line.Contains("Код") && line.Contains("НДС") && line.Contains("Цена");
        }

        private bool IsProductDataLine(string line)
        {
            // Проверяем, содержит ли строка числа с точками (формат данных товара)
            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 5 && decimal.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out _);
        }

        private decimal ExtractDecimal(string input)
        {
            try
            {
                // ЗАМЕНЯЕМ ЗАПЯТЫЕ НА ТОЧКИ для корректного парсинга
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
                // Игнорируем ошибки парсинга
            }
            return 0;
        }

        private bool ContainsDecimalNumber(string input)
        {
            return input.Any(c => char.IsDigit(c));
        }
    }
}