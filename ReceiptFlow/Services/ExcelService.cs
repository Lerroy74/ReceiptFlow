using System;
using System.IO;
using System.Linq;
using OfficeOpenXml;
using ReceiptFlow.Models;

namespace ReceiptFlow.Services
{
    /// <summary>
    /// Сервис для сохранения чеков в Excel файл
    /// </summary>
    public class ExcelService
    {
        private readonly string _filePath;

        public ExcelService(string filePath = null)
        {
            // Сохраняем в папку Documents или рабочую директорию
            _filePath = filePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "receipts.xlsx"
            );

            Console.WriteLine($"📁 Файл будет сохранен: {_filePath}");
        }
        /// <summary>
        /// Сохраняет чек в Excel файл (единый файл со всеми чеками)
        /// </summary>
        public void SaveReceipt(Receipt receipt)
        {
            try
            {
                // Проверяем валидность чека
                if (!receipt.IsValid())
                {
                    Console.WriteLine("Ошибка: Чек невалиден");
                    return;
                }

                // Установка лицензии
                ExcelPackage.License.SetNonCommercialPersonal("ReceiptFlow");

                using (var package = GetOrCreateExcelPackage())
                {
                    // Сохраняем заголовок чека
                    SaveReceiptHeader(package, receipt);

                    // Сохраняем товары чека
                    SaveReceiptItems(package, receipt);

                    // Сохраняем файл
                    package.SaveAs(new FileInfo(_filePath));

                    Console.WriteLine($"✅ Чек успешно сохранен в общий файл: {_filePath}");
                    Console.WriteLine($"   Магазин: {receipt.ShopName}");
                    Console.WriteLine($"   Сумма: {receipt.TotalAmount} руб.");
                    Console.WriteLine($"   Товаров: {receipt.Items.Count}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка при сохранении чека: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Сохраняет чек в отдельный файл (для тестирования)
        /// </summary>
        public void SaveReceiptToSeparateFile(Receipt receipt)
        {
            try
            {
                // Проверяем валидность чека
                if (!receipt.IsValid())
                {
                    Console.WriteLine("Ошибка: Чек невалиден");
                    return;
                }

                // Установка лицензии
                ExcelPackage.License.SetNonCommercialPersonal("ReceiptFlow");

                using (var package = new ExcelPackage())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Чек");

                    // Заголовок
                    worksheet.Cells["A1"].Value = "ЧЕК";
                    worksheet.Cells["A1:D1"].Merge = true;
                    worksheet.Cells["A1"].Style.Font.Bold = true;
                    worksheet.Cells["A1"].Style.Font.Size = 14;
                    worksheet.Cells["A1"].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                    // Основная информация о чеке
                    worksheet.Cells["A3"].Value = "Магазин:";
                    worksheet.Cells["B3"].Value = receipt.ShopName;

                    worksheet.Cells["A4"].Value = "Дата покупки:";
                    worksheet.Cells["B4"].Value = receipt.PurchaseDate.ToString("dd.MM.yyyy HH:mm");

                    worksheet.Cells["A5"].Value = "ID чека:";
                    worksheet.Cells["B5"].Value = receipt.Id;

                    worksheet.Cells["A6"].Value = "Способ оплаты:";
                    worksheet.Cells["B6"].Value = receipt.PaymentMethod;

                    worksheet.Cells["A7"].Value = "Скидка:";
                    worksheet.Cells["B7"].Value = receipt.Discount.ToString("C2");

                    worksheet.Cells["A8"].Value = "Итоговая сумма:";
                    worksheet.Cells["B8"].Value = receipt.TotalAmount.ToString("C2");
                    worksheet.Cells["B8"].Style.Font.Bold = true;

                    // Заголовок таблицы товаров
                    worksheet.Cells["A10"].Value = "Товары:";
                    worksheet.Cells["A10"].Style.Font.Bold = true;

                    // Шапка таблицы товаров
                    worksheet.Cells["A11"].Value = "№";
                    worksheet.Cells["B11"].Value = "Наименование";
                    worksheet.Cells["C11"].Value = "Количество";
                    worksheet.Cells["D11"].Value = "Цена";
                    worksheet.Cells["E11"].Value = "Сумма";

                    // Заполнение данных о товарах
                    int row = 12;
                    for (int i = 0; i < receipt.Items.Count; i++)
                    {
                        var item = receipt.Items[i];
                        worksheet.Cells[$"A{row}"].Value = i + 1;
                        worksheet.Cells[$"B{row}"].Value = item.Name;
                        worksheet.Cells[$"C{row}"].Value = item.Quantity;
                        worksheet.Cells[$"D{row}"].Value = item.Price.ToString("C2");
                        worksheet.Cells[$"E{row}"].Value = item.Sum.ToString("C2");
                        row++;
                    }

                    // Автоподбор ширины колонок
                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                    // Стили для шапки таблицы
                    using (var range = worksheet.Cells["A11:E11"])
                    {
                        range.Style.Font.Bold = true;
                        range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                        range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    }

                    // Сохранение файла с именем, включающим ID и дату
                    string fileName = $"Чек_{receipt.Id}_{receipt.PurchaseDate:yyyyMMdd_HHmmss}.xlsx";
                    package.SaveAs(new FileInfo(fileName));

                    Console.WriteLine($"📄 Чек успешно сохранен в отдельный файл: {fileName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка при сохранении чека в отдельный файл: {ex.Message}");
                throw;
            }
        }

        private ExcelPackage GetOrCreateExcelPackage()
        {
            try
            {
                FileInfo fileInfo = new FileInfo(_filePath);
                Console.WriteLine($"🔍 Проверяю файл: {_filePath}");
                Console.WriteLine($"   Файл существует: {fileInfo.Exists}");

                if (fileInfo.Exists)
                {
                    Console.WriteLine("📖 Открываю существующий файл...");
                    return new ExcelPackage(fileInfo);
                }
                else
                {
                    Console.WriteLine("🆕 Создаю новый файл...");
                    var package = new ExcelPackage();

                    // Создаем листы
                    var receiptsSheet = package.Workbook.Worksheets.Add("Чеки");
                    var itemsSheet = package.Workbook.Worksheets.Add("Товары");

                    // Заголовки для листа "Чеки"
                    receiptsSheet.Cells[1, 1].Value = "ID";
                    receiptsSheet.Cells[1, 2].Value = "Магазин";
                    receiptsSheet.Cells[1, 3].Value = "Дата";
                    receiptsSheet.Cells[1, 4].Value = "Сумма";
                    receiptsSheet.Cells[1, 5].Value = "Способ оплаты";
                    receiptsSheet.Cells[1, 6].Value = "Скидка";
                    receiptsSheet.Cells[1, 7].Value = "Время добавления";

                    // Заголовки для листа "Товары"
                    itemsSheet.Cells[1, 1].Value = "ID чека";
                    itemsSheet.Cells[1, 2].Value = "Товар";
                    itemsSheet.Cells[1, 3].Value = "Количество";
                    itemsSheet.Cells[1, 4].Value = "Единица";
                    itemsSheet.Cells[1, 5].Value = "Цена";
                    itemsSheet.Cells[1, 6].Value = "Сумма";
                    itemsSheet.Cells[1, 7].Value = "Скидка";
                    itemsSheet.Cells[1, 8].Value = "Цена со скидкой";

                    // Форматируем заголовки
                    receiptsSheet.Cells[1, 1, 1, 7].Style.Font.Bold = true;
                    itemsSheet.Cells[1, 1, 1, 8].Style.Font.Bold = true;

                    Console.WriteLine("✅ Новый файл создан с заголовками");
                    return package;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка при работе с Excel пакетом: {ex.Message}");
                throw;
            }
        }

        private void SaveReceiptHeader(ExcelPackage package, Receipt receipt)
        {
            try
            {
                var sheet = package.Workbook.Worksheets["Чеки"];

                // Находим первую свободную строку
                int row = sheet.Dimension?.End.Row + 1 ?? 2;
                Console.WriteLine($"   Записываю заголовок чека в строку: {row}");

                // Генерируем ID для чека если его нет
                if (receipt.Id == 0)
                {
                    receipt.Id = GenerateReceiptId(receipt);
                }

                sheet.Cells[row, 1].Value = receipt.Id;
                sheet.Cells[row, 2].Value = receipt.ShopName;
                sheet.Cells[row, 3].Value = receipt.PurchaseDate;
                sheet.Cells[row, 4].Value = receipt.TotalAmount;
                sheet.Cells[row, 5].Value = receipt.PaymentMethod;
                sheet.Cells[row, 6].Value = receipt.Discount;
                sheet.Cells[row, 7].Value = DateTime.Now;

                // Форматируем даты
                sheet.Cells[row, 3].Style.Numberformat.Format = "dd.MM.yyyy HH:mm";
                sheet.Cells[row, 7].Style.Numberformat.Format = "dd.MM.yyyy HH:mm";

                // Автоподбор ширины колонок
                sheet.Cells[sheet.Dimension.Address].AutoFitColumns();

                Console.WriteLine($"   ✅ Заголовок сохранен: {receipt.ShopName} - {receipt.TotalAmount} руб.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка сохранения заголовка: {ex.Message}");
                throw;
            }
        }

        private void SaveReceiptItems(ExcelPackage package, Receipt receipt)
        {
            try
            {
                var sheet = package.Workbook.Worksheets["Товары"];

                // Находим первую свободную строку
                int row = sheet.Dimension?.End.Row + 1 ?? 2;
                Console.WriteLine($"   Сохраняю {receipt.Items.Count} товаров начиная со строки: {row}");

                foreach (var item in receipt.Items)
                {
                    sheet.Cells[row, 1].Value = receipt.Id; // ID чека
                    sheet.Cells[row, 2].Value = item.Name;
                    sheet.Cells[row, 3].Value = item.Quantity;
                    sheet.Cells[row, 4].Value = item.Unit;
                    sheet.Cells[row, 5].Value = item.Price;
                    sheet.Cells[row, 6].Value = item.Sum;
                    sheet.Cells[row, 7].Value = item.Discount;
                    sheet.Cells[row, 8].Value = item.GetPriceAfterDiscount();

                    Console.WriteLine($"     ✅ Товар: {item.Name} - {item.Quantity} × {item.Price} = {item.Sum}");
                    row++;
                }

                // Автоподбор ширины колонок
                sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка сохранения товаров: {ex.Message}");
                throw;
            }
        }

        private int GenerateReceiptId(Receipt receipt)
        {
            // Генерируем ID на основе данных чека
            var idString = $"{receipt.ShopName}_{receipt.PurchaseDate:yyyyMMddHHmmss}_{receipt.TotalAmount}";
            return Math.Abs(idString.GetHashCode());
        }

        /// <summary>
        /// Показывает статистику по сохраненным чекам
        /// </summary>
        public void ShowStatistics()
        {
            try
            {
                Console.WriteLine($"\n📊 Проверяю статистику в файле: {_filePath}");

                if (!File.Exists(_filePath))
                {
                    Console.WriteLine("❌ Файл с чеками не найден!");
                    return;
                }

                Console.WriteLine("✅ Файл найден, читаю данные...");

                using (var package = new ExcelPackage(new FileInfo(_filePath)))
                {
                    var receiptsSheet = package.Workbook.Worksheets["Чеки"];

                    if (receiptsSheet.Dimension == null || receiptsSheet.Dimension.Rows <= 1)
                    {
                        Console.WriteLine("📊 В файле нет данных о чеках (только заголовки)");
                        return;
                    }

                    int receiptCount = receiptsSheet.Dimension.Rows - 1; // minus header

                    Console.WriteLine($"\n📊 СТАТИСТИКА ПО ЧЕКАМ:");
                    Console.WriteLine($"   Всего чеков: {receiptCount}");

                    if (receiptCount > 0)
                    {
                        // Сумма всех покупок
                        decimal totalSpent = 0;
                        for (int row = 2; row <= receiptsSheet.Dimension.Rows; row++)
                        {
                            totalSpent += receiptsSheet.Cells[row, 4].GetValue<decimal>();
                        }

                        Console.WriteLine($"   Общая сумма: {totalSpent} руб.");
                        Console.WriteLine($"   Средний чек: {totalSpent / receiptCount:F2} руб.");

                        // Статистика по магазинам
                        var shops = receiptsSheet.Cells[2, 2, receiptsSheet.Dimension.Rows, 2]
                            .Select(c => c.Value?.ToString())
                            .GroupBy(x => x)
                            .OrderByDescending(g => g.Count());

                        Console.WriteLine($"\n   🏪 Статистика по магазинам:");
                        foreach (var shop in shops)
                        {
                            Console.WriteLine($"      {shop.Key}: {shop.Count()} чеков");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка чтения статистики: {ex.Message}");
            }
        }

        /// <summary>
        /// Проверяет доступность файла
        /// </summary>
        public void CheckFileAccess()
        {
            try
            {
                Console.WriteLine($"\n🔍 ПРОВЕРКА ДОСТУПА К ФАЙЛУ:");
                Console.WriteLine($"   Путь: {_filePath}");
                Console.WriteLine($"   Файл существует: {File.Exists(_filePath)}");

                if (File.Exists(_filePath))
                {
                    var fileInfo = new FileInfo(_filePath);
                    Console.WriteLine($"   Размер: {fileInfo.Length} байт");
                    Console.WriteLine($"   Создан: {fileInfo.CreationTime}");
                    Console.WriteLine($"   Изменен: {fileInfo.LastWriteTime}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка проверки файла: {ex.Message}");
            }
        }
    }
}