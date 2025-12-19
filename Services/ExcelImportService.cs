using OfficeOpenXml;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;
using System.IO;
using Microsoft.EntityFrameworkCore;

namespace ShoeStoreApp.Services
{
    public class ExcelImportService
    {
        private readonly ShoeStoreDbContext _context;

        public ExcelImportService(ShoeStoreDbContext context)
        {
            _context = context;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public async Task<bool> ImportProductsAsync(string filePath)
        {
            try
            {
                using var package = new ExcelPackage(new FileInfo(filePath));
                var worksheet = package.Workbook.Worksheets[0];

                if (worksheet.Dimension == null)
                {
                    System.Windows.MessageBox.Show("Файл товаров пуст", "Предупреждение",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return true;
                }

                var rowCount = worksheet.Dimension.Rows;

                for (int row = 2; row <= rowCount; row++)
                {
                    var articleNumber = worksheet.Cells[row, 1].Text?.Trim();
                    if (string.IsNullOrEmpty(articleNumber)) continue;

                    var photoPath = worksheet.Cells[row, 5].Text?.Trim();

                    if (!string.IsNullOrEmpty(photoPath) && photoPath.Contains("\\"))
                    {
                        photoPath = Path.GetFileName(photoPath);
                    }

                    if (row <= 4)
                    {
                        System.Diagnostics.Debug.WriteLine($"Import Row {row}: Article={articleNumber}, Photo='{photoPath}'");
                    }

                    var product = new Product
                    {
                        ArticleNumber = articleNumber,
                        Name = worksheet.Cells[row, 2].Text?.Trim() ?? "",
                        Description = worksheet.Cells[row, 3].Text?.Trim() ?? "",
                        Category = worksheet.Cells[row, 4].Text?.Trim() ?? "",
                        Photo = photoPath,
                        Manufacturer = worksheet.Cells[row, 6].Text?.Trim() ?? "",
                        Supplier = worksheet.Cells[row, 7].Text?.Trim() ?? "",
                        Cost = decimal.TryParse(worksheet.Cells[row, 8].Text?.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var cost) ? cost : 0,
                        DiscountAmount = byte.TryParse(worksheet.Cells[row, 9].Text, out var discount) ? discount : null,
                        QuantityInStock = int.TryParse(worksheet.Cells[row, 10].Text, out var quantity) ? quantity : 0,
                        Status = worksheet.Cells[row, 11].Text?.Trim()
                    };

                    var existing = await _context.Products.FindAsync(product.ArticleNumber);
                    if (existing == null)
                        _context.Products.Add(product);
                    else
                    {
                        existing.Name = product.Name;
                        existing.Description = product.Description;
                        existing.Category = product.Category;
                        existing.Photo = product.Photo;
                        existing.Manufacturer = product.Manufacturer;
                        existing.Supplier = product.Supplier;
                        existing.Cost = product.Cost;
                        existing.DiscountAmount = product.DiscountAmount;
                        existing.QuantityInStock = product.QuantityInStock;
                        existing.Status = product.Status;
                    }
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка импорта товаров: {ex.Message}\n\nВнутреннее исключение: {ex.InnerException?.Message}",
                    "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        public async Task<bool> ImportUsersAsync(string filePath)
        {
            try
            {
                using var package = new ExcelPackage(new FileInfo(filePath));
                var worksheet = package.Workbook.Worksheets[0];
                var rowCount = worksheet.Dimension.Rows;

                for (int row = 2; row <= rowCount; row++)
                {
                    if (!int.TryParse(worksheet.Cells[row, 1].Text, out var userId)) continue;

                    var user = new User
                    {
                        UserID = userId,
                        UserSurname = worksheet.Cells[row, 2].Text,
                        UserName = worksheet.Cells[row, 3].Text,
                        UserPatronymic = worksheet.Cells[row, 4].Text,
                        UserLogin = worksheet.Cells[row, 5].Text,
                        UserPassword = worksheet.Cells[row, 6].Text,
                        UserRole = int.TryParse(worksheet.Cells[row, 7].Text, out var role) ? role : 1
                    };

                    var existing = await _context.Users.FindAsync(user.UserID);
                    if (existing == null)
                        _context.Users.Add(user);
                    else
                    {
                        _context.Entry(existing).CurrentValues.SetValues(user);
                    }
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка импорта пользователей: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        public async Task<bool> ImportPickupPointsAsync(string filePath)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"=== ImportPickupPoints START ===");
                System.Diagnostics.Debug.WriteLine($"File path: {filePath}");
                System.Diagnostics.Debug.WriteLine($"File exists: {File.Exists(filePath)}");

                using var package = new ExcelPackage(new FileInfo(filePath));
                System.Diagnostics.Debug.WriteLine($"Package loaded, Workbook has {package.Workbook.Worksheets.Count} worksheets");

                var worksheet = package.Workbook.Worksheets[0];
                System.Diagnostics.Debug.WriteLine($"Worksheet name: {worksheet.Name}");

                if (worksheet.Dimension == null)
                {
                    System.Diagnostics.Debug.WriteLine("WARNING: Worksheet.Dimension is NULL");
                    System.Windows.MessageBox.Show("Файл пунктов выдачи пуст", "Предупреждение",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return true;
                }

                var rowCount = worksheet.Dimension.Rows;
                System.Diagnostics.Debug.WriteLine($"ImportPickupPoints: Found {rowCount} rows, {worksheet.Dimension.Columns} columns");

                int importedCount = 0;
                List<string> errors = new List<string>();

                for (int row = 2; row <= rowCount; row++)
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"\n--- Processing Row {row} ---");

                        var idText = worksheet.Cells[row, 1].Text;
                        System.Diagnostics.Debug.WriteLine($"  ID text: '{idText}'");

                        if (!int.TryParse(idText, out var id))
                        {
                            System.Diagnostics.Debug.WriteLine($"  Row {row}: Skipped - invalid ID");
                            errors.Add($"Row {row}: Invalid ID '{idText}'");
                            continue;
                        }

                        var indexText = worksheet.Cells[row, 2].Text;
                        var cityText = worksheet.Cells[row, 3].Text;
                        var streetText = worksheet.Cells[row, 4].Text;
                        var houseText = worksheet.Cells[row, 5].Text;

                        System.Diagnostics.Debug.WriteLine($"  Index text: '{indexText}'");
                        System.Diagnostics.Debug.WriteLine($"  City text: '{cityText}'");
                        System.Diagnostics.Debug.WriteLine($"  Street text: '{streetText}'");
                        System.Diagnostics.Debug.WriteLine($"  House text: '{houseText}'");

                        var pickupPoint = new PickupPoint
                        {
                            PickupPointID = id,
                            Index = int.TryParse(indexText, out var index) ? index : 0,
                            City = cityText?.Trim() ?? "",
                            Street = streetText?.Trim() ?? "",
                            HouseNumber = houseText?.Trim() ?? ""
                        };

                        System.Diagnostics.Debug.WriteLine($"  Created object: ID={pickupPoint.PickupPointID}, Index={pickupPoint.Index}, City='{pickupPoint.City}', Street='{pickupPoint.Street}', House='{pickupPoint.HouseNumber}'");

                        var existing = await _context.PickupPoints.FindAsync(pickupPoint.PickupPointID);
                        if (existing == null)
                        {
                            _context.PickupPoints.Add(pickupPoint);
                            System.Diagnostics.Debug.WriteLine($"  Action: ADDED to context");
                            importedCount++;
                        }
                        else
                        {
                            _context.Entry(existing).CurrentValues.SetValues(pickupPoint);
                            System.Diagnostics.Debug.WriteLine($"  Action: UPDATED existing");
                            importedCount++;
                        }
                    }
                    catch (Exception rowEx)
                    {
                        var errorMsg = $"Row {row}: {rowEx.Message}";
                        System.Diagnostics.Debug.WriteLine($"  ERROR in row {row}: {rowEx.Message}");
                        System.Diagnostics.Debug.WriteLine($"  Stack: {rowEx.StackTrace}");
                        errors.Add(errorMsg);
                    }
                }

                System.Diagnostics.Debug.WriteLine($"\n=== About to SaveChangesAsync, {importedCount} records pending ===");

                try
                {
                    var savedCount = await _context.SaveChangesAsync();
                    System.Diagnostics.Debug.WriteLine($"=== SaveChangesAsync completed: {savedCount} records saved ===");
                }
                catch (Exception saveEx)
                {
                    System.Diagnostics.Debug.WriteLine($"=== SaveChangesAsync FAILED: {saveEx.Message} ===");
                    System.Diagnostics.Debug.WriteLine($"Inner exception: {saveEx.InnerException?.Message}");
                    throw;
                }

                System.Diagnostics.Debug.WriteLine($"ImportPickupPoints: Import complete - {importedCount} processed, {errors.Count} errors");

                if (errors.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine("Errors:");
                    foreach (var error in errors)
                    {
                        System.Diagnostics.Debug.WriteLine($"  {error}");
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка импорта пунктов выдачи: {ex.Message}\n\nВнутреннее исключение: {ex.InnerException?.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        public async Task<bool> ImportOrdersAsync(string filePath)
        {
            try
            {
                using var package = new ExcelPackage(new FileInfo(filePath));
                var worksheet = package.Workbook.Worksheets[0];

                if (worksheet.Dimension == null)
                {
                    System.Windows.MessageBox.Show("Файл заказов пуст", "Предупреждение",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return true;
                }

                var rowCount = worksheet.Dimension.Rows;
                int importedCount = 0;
                int skippedCount = 0;

                for (int row = 2; row <= rowCount; row++)
                {
                    try
                    {
                        if (!int.TryParse(worksheet.Cells[row, 1].Text, out var orderId))
                        {
                            skippedCount++;
                            continue;
                        }

                        var articleNumber = worksheet.Cells[row, 2].Text;
                        if (string.IsNullOrWhiteSpace(articleNumber))
                        {
                            skippedCount++;
                            continue;
                        }

                        var productExists = await _context.Products.FindAsync(articleNumber);
                        if (productExists == null)
                        {
                            System.Diagnostics.Debug.WriteLine($"Заказ {orderId}: товар {articleNumber} не найден");
                            skippedCount++;
                            continue;
                        }

                        int pickupPointId = int.TryParse(worksheet.Cells[row, 5].Text, out var pp) ? pp : 1;
                        var pickupPointExists = await _context.PickupPoints.FindAsync(pickupPointId);
                        if (pickupPointExists == null)
                        {
                            System.Diagnostics.Debug.WriteLine($"Заказ {orderId}: пункт выдачи {pickupPointId} не найден");
                            skippedCount++;
                            continue;
                        }

                        int? clientId = int.TryParse(worksheet.Cells[row, 6].Text, out var cId) ? (int?)cId : null;
                        if (clientId.HasValue)
                        {
                            var clientExists = await _context.Users.FindAsync(clientId.Value);
                            if (clientExists == null)
                            {
                                System.Diagnostics.Debug.WriteLine($"Заказ {orderId}: клиент {clientId} не найден, заказ будет без клиента");
                                clientId = null;
                            }
                        }

                        var order = new Order
                        {
                            OrderID = orderId,
                            OrderArticleNumber = articleNumber,
                            OrderDate = DateTime.TryParse(worksheet.Cells[row, 3].Text, out var orderDate) ? orderDate : DateTime.Now,
                            OrderDeliveryDate = DateTime.TryParse(worksheet.Cells[row, 4].Text, out var deliveryDate) ? deliveryDate : DateTime.Now.AddDays(3),
                            OrderPickupPoint = pickupPointId,
                            OrderClientID = clientId,
                            OrderCode = int.TryParse(worksheet.Cells[row, 7].Text, out var code) ? code : new Random().Next(100, 999),
                            OrderStatus = string.IsNullOrWhiteSpace(worksheet.Cells[row, 8].Text) ? "Новый" : worksheet.Cells[row, 8].Text
                        };

                        var existing = await _context.Orders.FindAsync(order.OrderID);
                        if (existing == null)
                        {
                            _context.Orders.Add(order);
                            importedCount++;
                        }
                        else
                        {
                            existing.OrderArticleNumber = order.OrderArticleNumber;
                            existing.OrderDate = order.OrderDate;
                            existing.OrderDeliveryDate = order.OrderDeliveryDate;
                            existing.OrderPickupPoint = order.OrderPickupPoint;
                            existing.OrderClientID = order.OrderClientID;
                            existing.OrderCode = order.OrderCode;
                            existing.OrderStatus = order.OrderStatus;
                            importedCount++;
                        }
                    }
                    catch (Exception rowEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка в строке {row}: {rowEx.Message}");
                        skippedCount++;
                    }
                }

                await _context.SaveChangesAsync();

                if (skippedCount > 0)
                {
                    System.Windows.MessageBox.Show($"Импортировано заказов: {importedCount}\nПропущено: {skippedCount}",
                        "Импорт заказов",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка импорта заказов: {ex.Message}\n\nВнутреннее исключение: {ex.InnerException?.Message}",
                    "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return false;
            }
        }

        public async Task<bool> ImportAllDataAsync(string importFolderPath)
        {
            bool success = true;
            var messages = new System.Text.StringBuilder();

            var productsFile = Path.Combine(importFolderPath, "Tovar.xlsx");
            if (File.Exists(productsFile))
            {
                var result = await ImportProductsAsync(productsFile);
                success &= result;
                var count = await _context.Products.CountAsync();
                messages.AppendLine($"Товары: {count} записей");
            }
            else
            {
                messages.AppendLine("Товары: файл не найден");
            }

            var usersFile = Path.Combine(importFolderPath, "user_import.xlsx");
            if (File.Exists(usersFile))
            {
                var result = await ImportUsersAsync(usersFile);
                success &= result;
                var count = await _context.Users.CountAsync();
                messages.AppendLine($"Пользователи: {count} записей");
            }
            else
            {
                messages.AppendLine("Пользователи: файл не найден");
            }

            var pickupPointsFile = Path.Combine(importFolderPath, "Пункты выдачи_import.xlsx");
            if (File.Exists(pickupPointsFile))
            {
                var result = await ImportPickupPointsAsync(pickupPointsFile);
                success &= result;
                var count = await _context.PickupPoints.CountAsync();
                messages.AppendLine($"Пункты выдачи: {count} записей");
            }
            else
            {
                messages.AppendLine("Пункты выдачи: файл не найден");
            }

            var ordersFile = Path.Combine(importFolderPath, "Заказ_import.xlsx");
            if (File.Exists(ordersFile))
            {
                var result = await ImportOrdersAsync(ordersFile);
                success &= result;
                var count = await _context.Orders.CountAsync();
                messages.AppendLine($"Заказы: {count} записей");
            }
            else
            {
                messages.AppendLine("Заказы: файл не найден");
            }

            System.Windows.MessageBox.Show(
                $"Результаты импорта:\n\n{messages}",
                "Импорт завершен",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);

            return success;
        }
    }
}