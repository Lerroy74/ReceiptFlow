using System;
using ReceiptFlow.Models;
using ReceiptFlow.Parsers;
using ReceiptFlow.Services;

namespace ReceiptFlow
{
    class Program
    {
        private static ExcelService _excelService;

        static void Main(string[] args)
        {
            Console.WriteLine("=== ReceiptFlow - Парсер чеков ===\n");

            // Инициализируем сервис Excel
            _excelService = new ExcelService();

            // Проверяем доступ к файлу
            _excelService.CheckFileAccess();
            Console.WriteLine();

            try
            {
                // Остальной код без изменений...
                var parserService = new ReceiptParserService();
                parserService.ListAvailableParsers();
                Console.WriteLine();

                // ТЕСТ 1: Чек из Ленты
                Console.WriteLine("🧪 ТЕСТ 1: Чек из Ленты");
                Console.WriteLine(new string('─', 40));
                string receiptText1 = GetLentaReceiptText();
                var receipt1 = parserService.ParseReceipt(receiptText1);
                DisplayReceipt(receipt1);

                // Сохраняем чек в Excel
                if (receipt1 != null && receipt1.IsValid())
                {
                    _excelService.SaveReceipt(receipt1);
                }

                Console.WriteLine("\n" + new string('=', 60) + "\n");

                // ТЕСТ 2: Чек из Бэст Прайс
                Console.WriteLine("🧪 ТЕСТ 2: Чек из Бэст Прайс");
                Console.WriteLine(new string('─', 40));
                string receiptText2 = GetBestPriceReceiptText();
                var receipt2 = parserService.ParseReceipt(receiptText2);
                DisplayReceipt(receipt2);

                // Сохраняем чек в Excel
                if (receipt2 != null && receipt2.IsValid())
                {
                    _excelService.SaveReceipt(receipt2);
                }

                Console.WriteLine("\n" + new string('=', 60) + "\n");

                // Показываем статистику
                _excelService.ShowStatistics();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.WriteLine($"Подробности: {ex.StackTrace}");
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static string GetLentaReceiptText()
        {
            return @"Кассовый чек
Приход (Продажа товара)
Кассовый чек № 23	Документ на продажу № 21
Код	НДС	Цена	Кол-во	Ед.изм.	Скидка	Сумма

Пакет ЛЕНТA 9кг
 
1.25	7.89	1.0	шт	0.4	7.49
Признак способа расчета	Полный расчет

Вода AQUA MINERALE Act Цитрус негаз 0.5L
 
10.83	94.73	1.0	шт	29.74	64.99
Признак способа расчета	Полный расчет

Сосиски ЧЕРКИЗОВО Венские защ ат вес
 
47.14	657.89	1.206	кг	274.85	518.57
Признак способа расчета	Полный расчет
Итого к оплате	591.05
БЕЗНАЛИЧНЫМИ	591.05
СУММА НДС 20%	12.08
СУММА НДС 10%	47.14
Ваша скидка
по карте Лента	304.99
В чеке применена карта	470012284404
Начислено баллов	0.00
Баланс баллов	8.50
Начислено фишек	1.00
Баланс фишек	3.00
По состоянию на	17.11.2025";
        }

        static string GetBestPriceReceiptText()
        {
            return @"ООО ""Бэст Прайс""
ИНН: 5047085094
Магазин №5365
454000, Челябинская обл., г. Челябинск, пр-т Комсомольcкий, д. 118
Кассовый чек. Приход
Смена №: 117
Чек №: 206
17.11.2025 15:38
Кассир: Кассир Хакимова
№	Наименование	Цена за ед.	Кол.	Сумма

1.	Т/бум.PAPIA SILK EDITION 3сл.16рул.WR	320.00	1	320.00
Товар
Полный расчет
НДС 20%		53.33

2.	Салф.спирт.антисеп.135*185мм,10шт. ГРАНИ	59.00	1	59.00
Товар
Полный расчет
НДС 10%		5.36

3.	Воздушные зерна риса в сах/сир. 30г Ад	13.70	2	27.40
Товар
Полный расчет
НДС 10%		2.49

4.	Крем д/рук CAMAY 110 мл асс	69.00	1	69.00
Товар
Полный расчет
НДС 20%		11.50
СУММА НДС 20%	64.83
СУММА НДС 10%	7.85

ИТОГО:	475.40
Безналичными	475.40

Применяемая система налогообложения	ОСН
Сайт ФНС	www.nalog.gov.ru
Эл. почта отправителя	echeck@1-ofd.ru
Телефон или эл. почта покупателя	Lerroy74@mail.ru
РН ККТ: 0004406650019351
№ ФД: 16723
№ ФН: 7384440900804110
ФПД: 1742695601
Версия ФФД: 1.2";
        }

        static void DisplayReceipt(Receipt receipt)
        {
            if (receipt == null || !receipt.IsValid())
            {
                Console.WriteLine("❌ Не удалось распознать чек");
                return;
            }

            Console.WriteLine("✅ Чек успешно распознан!");
            Console.WriteLine($"🏪 Магазин: {receipt.ShopName}");
            Console.WriteLine($"📅 Дата: {receipt.PurchaseDate:dd.MM.yyyy}");
            Console.WriteLine($"💳 Сумма: {receipt.TotalAmount} руб.");
            Console.WriteLine($"💰 Способ оплаты: {receipt.PaymentMethod}");
            Console.WriteLine($"🎫 Общая скидка по чеку: {receipt.Discount} руб.");

            Console.WriteLine("\n🛍️ Товары:");
            Console.WriteLine(new string('─', 60));

            foreach (var item in receipt.Items)
            {
                Console.WriteLine($"📦 {item.Name}");
                Console.WriteLine($"   {item.Quantity} {item.Unit} × {item.Price} руб.");

                if (item.Discount > 0)
                {
                    Console.WriteLine($"   🎫 Скидка: -{item.Discount} руб. ({item.GetDiscountPercentage():F1}%)");
                    Console.WriteLine($"   💰 Итоговая цена: {item.GetPriceAfterDiscount():F2} руб. за {item.Unit}");
                }

                Console.WriteLine($"   💵 Сумма: {item.Sum} руб.");
                Console.WriteLine();
            }

            Console.WriteLine(new string('─', 60));
        }
    }
}