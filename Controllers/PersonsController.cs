using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Authorize]
    public class PersonsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PersonsController> _logger;

        public PersonsController(ApplicationDbContext context, ILogger<PersonsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ============================================================
        // GET: Persons - СПИСОК ВСЕХ СОТРУДНИКОВ
        // ============================================================
        public async Task<IActionResult> Index(string? searchString)
        {
            try
            {
                ViewData["CurrentFilter"] = searchString;

                var persons = from p in _context.Persons
                              select p;

                if (!string.IsNullOrEmpty(searchString))
                {
                    persons = persons.Where(p =>
                        p.InventoryNumber.Contains(searchString) ||
                        (p.FullName != null && p.FullName.Contains(searchString)) ||
                        (p.Position != null && p.Position.Contains(searchString)) ||
                        (p.ResearchDirection != null && p.ResearchDirection.Contains(searchString)) ||
                        (p.Awards != null && p.Awards.Contains(searchString))
                    );
                }

                var result = await persons.OrderBy(p => p.InventoryNumber).ToListAsync();
                ViewBag.IsAdmin = User.IsInRole("Admin");
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка сотрудников");
                TempData["Error"] = "Ошибка при загрузке данных";
                return View(new List<Person>());
            }
        }

        // ============================================================
        // GET: Persons/Details/5 - ПРОСМОТР СОТРУДНИКА
        // ============================================================
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var person = await _context.Persons
                    .Include(p => p.Videos)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (person == null)
                    return NotFound();

                ViewBag.IsAdmin = User.IsInRole("Admin");
                return View(person);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении сотрудника с ID {id}");
                TempData["Error"] = "Ошибка при загрузке данных";
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================================================
        // GET: Persons/Create - ФОРМА ДОБАВЛЕНИЯ
        // ============================================================
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new Person());
        }

        // ============================================================
        // POST: Persons/Create - СОХРАНЕНИЕ НОВОГО СОТРУДНИКА
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Person person, IFormFile? photo, IFormFile? audioFile)
        {
            try
            {
                Console.WriteLine($"========== СОЗДАНИЕ ==========");
                Console.WriteLine($"InventoryNumber: '{person.InventoryNumber}'");
                Console.WriteLine($"FullName: '{person.FullName}'");
                Console.WriteLine($"Photo: {(photo != null ? $"{photo.Length} байт" : "нет")}");
                Console.WriteLine($"Audio: {(audioFile != null ? $"{audioFile.Length} байт" : "нет")}");

                if (!ModelState.IsValid)
                {
                    return View(person);
                }

                if (string.IsNullOrWhiteSpace(person.InventoryNumber))
                {
                    ModelState.AddModelError("InventoryNumber", "Инвентарный номер обязателен");
                    return View(person);
                }

                var exists = await _context.Persons.AnyAsync(p => p.InventoryNumber == person.InventoryNumber);
                if (exists)
                {
                    ModelState.AddModelError("InventoryNumber", $"Инвентарный номер '{person.InventoryNumber}' уже существует!");
                    return View(person);
                }

                // ===== ОБРАБОТКА ФОТО =====
                if (photo != null && photo.Length > 0)
                {
                    try
                    {
                        if (photo.Length > 10 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Файл слишком большой. Максимум 10 МБ.");
                            return View(person);
                        }

                        using var ms = new MemoryStream();
                        await photo.CopyToAsync(ms);
                        person.Photo = ms.ToArray();
                        Console.WriteLine($"Фото загружено: {photo.Length} байт");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка фото: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке фото");
                        return View(person);
                    }
                }

                // ===== ОБРАБОТКА АУДИО =====
                if (audioFile != null && audioFile.Length > 0)
                {
                    try
                    {
                        if (audioFile.Length > 50 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Аудио файл слишком большой. Максимум 50 МБ.");
                            return View(person);
                        }

                        using var ms = new MemoryStream();
                        await audioFile.CopyToAsync(ms);
                        person.MuseumCommentAudio = ms.ToArray();
                        Console.WriteLine($"Аудио загружено: {audioFile.Length} байт");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка аудио: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке аудио");
                        return View(person);
                    }
                }

                _context.Persons.Add(person);
                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Сотрудник {person.InventoryNumber} создан");
                TempData["Success"] = $"Сотрудник '{person.FullName ?? person.InventoryNumber}' успешно добавлен!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА: {ex.Message}");
                Console.WriteLine($"СТЕК: {ex.StackTrace}");
                ModelState.AddModelError("", $"Ошибка: {ex.Message}");
                return View(person);
            }
        }

        // ============================================================
        // GET: Persons/Edit/5 - ФОРМА РЕДАКТИРОВАНИЯ
        // ============================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var person = await _context.Persons.FindAsync(id);
                if (person == null)
                    return NotFound();
                return View(person);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка редактирования ID {id}");
                TempData["Error"] = "Ошибка при загрузке данных";
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================================================
        // POST: Persons/Edit/5 - СОХРАНЕНИЕ ИЗМЕНЕНИЙ
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Person person, IFormFile? photo, IFormFile? audioFile)
        {
            if (id != person.Id)
                return NotFound();

            try
            {
                Console.WriteLine($"========== РЕДАКТИРОВАНИЕ ID {id} ==========");

                var existingPerson = await _context.Persons.FindAsync(id);
                if (existingPerson == null)
                    return NotFound();

                if (existingPerson.InventoryNumber != person.InventoryNumber &&
                    await _context.Persons.AnyAsync(p => p.InventoryNumber == person.InventoryNumber))
                {
                    ModelState.AddModelError("InventoryNumber", "Инвентарный номер уже существует");
                    return View(person);
                }

                // ===== ПРОВЕРКА: ИЗМЕНИЛОСЬ ЛИ ФИО =====
                bool nameChanged = existingPerson.FullName != person.FullName;

                existingPerson.InventoryNumber = person.InventoryNumber;
                existingPerson.FullName = person.FullName;
                existingPerson.LifeDates = person.LifeDates;
                existingPerson.Position = person.Position;
                existingPerson.Role = person.Role;
                existingPerson.Awards = person.Awards;
                existingPerson.ResearchDirection = person.ResearchDirection;
                existingPerson.Note = person.Note;
                existingPerson.Video = person.Video;
                existingPerson.MuseumComment = person.MuseumComment;
                existingPerson.OfficerComment = person.OfficerComment;

                // ===== ЕСЛИ ФИО ИЗМЕНИЛОСЬ - ОЧИЩАЕМ СВЯЗЬ С ВИДЕО =====
                if (nameChanged)
                {
                    var videos = await _context.Videos.Where(v => v.PersonId == id).ToListAsync();
                    foreach (var video in videos)
                    {
                        video.PersonFullName = null;
                        video.PersonId = null;
                    }
                    existingPerson.Video = null;
                    Console.WriteLine($"ФИО изменено, видео очищены");
                }

                // ===== ОБНОВЛЕНИЕ ФОТО =====
                if (photo != null && photo.Length > 0)
                {
                    try
                    {
                        if (photo.Length > 10 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Файл слишком большой. Максимум 10 МБ.");
                            return View(person);
                        }

                        using var ms = new MemoryStream();
                        await photo.CopyToAsync(ms);
                        existingPerson.Photo = ms.ToArray();
                        Console.WriteLine($"Фото обновлено: {photo.Length} байт");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка фото: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке фото");
                        return View(person);
                    }
                }

                // ===== ОБНОВЛЕНИЕ АУДИО =====
                if (audioFile != null && audioFile.Length > 0)
                {
                    try
                    {
                        if (audioFile.Length > 50 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Аудио файл слишком большой. Максимум 50 МБ.");
                            return View(person);
                        }

                        using var ms = new MemoryStream();
                        await audioFile.CopyToAsync(ms);
                        existingPerson.MuseumCommentAudio = ms.ToArray();
                        Console.WriteLine($"Аудио обновлено: {audioFile.Length} байт");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка аудио: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке аудио");
                        return View(person);
                    }
                }

                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Сотрудник ID {id} обновлен");
                TempData["Success"] = $"Сотрудник '{existingPerson.FullName ?? existingPerson.InventoryNumber}' успешно обновлен!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА: {ex.Message}");
                Console.WriteLine($"СТЕК: {ex.StackTrace}");
                ModelState.AddModelError("", $"Ошибка: {ex.Message}");
                return View(person);
            }
        }

        // ============================================================
        // POST: Persons/Delete/5 - УДАЛЕНИЕ СОТРУДНИКА
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var person = await _context.Persons.FindAsync(id);
                if (person != null)
                {
                    // ===== ПРИ УДАЛЕНИИ СОТРУДНИКА ОЧИЩАЕМ СВЯЗЬ С ВИДЕО =====
                    var videos = await _context.Videos.Where(v => v.PersonId == id).ToListAsync();
                    foreach (var video in videos)
                    {
                        video.PersonFullName = null;
                        video.PersonId = null;
                    }

                    var name = person.FullName ?? person.InventoryNumber;
                    _context.Persons.Remove(person);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Сотрудник '{name}' удален!";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка удаления ID {id}");
                TempData["Error"] = $"Ошибка: {ex.Message}";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool PersonExists(int id)
        {
            return _context.Persons.Any(e => e.Id == id);
        }

        // ============================================================
        // GET: Persons/GetPhoto/5 - ПОЛУЧЕНИЕ ФОТО
        // ============================================================
        [HttpGet]
        public IActionResult GetPhoto(int id)
        {
            try
            {
                var person = _context.Persons.Find(id);
                if (person?.Photo == null)
                    return NotFound();

                return File(person.Photo, "image/jpeg");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении фото ID {id}");
                return NotFound();
            }
        }

        // ============================================================
        // GET: Persons/GetAudio/5 - ПОЛУЧЕНИЕ АУДИО
        // ============================================================
        [HttpGet]
        public IActionResult GetAudio(int id)
        {
            try
            {
                var person = _context.Persons.Find(id);
                if (person?.MuseumCommentAudio == null)
                    return NotFound();

                return File(person.MuseumCommentAudio, "audio/wav");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении аудио ID {id}");
                return NotFound();
            }
        }

        // ============================================================
        // ===== ЭКСПОРТ В EXCEL =====
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> ExportExcel()
        {
            try
            {
                var persons = await _context.Persons.OrderBy(p => p.InventoryNumber).ToListAsync();

                if (persons.Count == 0)
                {
                    TempData["Error"] = "Нет данных для экспорта!";
                    return RedirectToAction(nameof(Index));
                }

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Сотрудники");

                // ===== ЗАГОЛОВКИ =====
                var headers = new string[]
                {
                    "Инв. номер",
                    "ФИО",
                    "Даты жизни",
                    "Должность в Глиц",
                    "Роль (боевой путь)",
                    "Награды",
                    "Направление исследований",
                    "Примечание",
                    "Видео",
                    "Комментарий музейного работника",
                    "Комментарий офицера"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cells[1, i + 1];
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(173, 216, 230));
                    cell.Style.Font.Color.SetColor(System.Drawing.Color.Black);
                }

                // ===== ДАННЫЕ =====
                for (int i = 0; i < persons.Count; i++)
                {
                    var p = persons[i];
                    var row = i + 2;

                    worksheet.Cells[row, 1].Value = p.InventoryNumber;
                    worksheet.Cells[row, 2].Value = p.FullName;
                    worksheet.Cells[row, 3].Value = p.LifeDates;
                    worksheet.Cells[row, 4].Value = p.Position;
                    worksheet.Cells[row, 5].Value = p.Role;
                    worksheet.Cells[row, 6].Value = p.Awards;
                    worksheet.Cells[row, 7].Value = p.ResearchDirection;
                    worksheet.Cells[row, 8].Value = p.Note;
                    worksheet.Cells[row, 9].Value = p.Video;
                    worksheet.Cells[row, 10].Value = p.MuseumComment;
                    worksheet.Cells[row, 11].Value = p.OfficerComment;
                }

                // ===== АВТОПОДБОР ШИРИНЫ =====
                worksheet.Cells.AutoFitColumns();

                // ===== СОХРАНЕНИЕ =====
                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return File(
                    stream,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Сотрудники_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при экспорте в Excel");
                TempData["Error"] = $"Ошибка при экспорте: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================================================
        // ТЕСТОВЫЙ МЕТОД
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> TestAdd()
        {
            try
            {
                var exists = await _context.Persons.AnyAsync(p => p.InventoryNumber == "999");
                if (exists)
                {
                    TempData["Error"] = "Номер 999 уже существует!";
                    return RedirectToAction(nameof(Index));
                }

                var person = new Person
                {
                    InventoryNumber = "999",
                    FullName = "Тестовый сотрудник",
                    Position = "Тестовая должность"
                };

                _context.Persons.Add(person);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Тестовый сотрудник добавлен!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА: {ex.Message}");
                TempData["Error"] = $"Ошибка: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> ShowAll()
        {
            var all = await _context.Persons.ToListAsync();
            Console.WriteLine($"Всего: {all.Count} записей");
            foreach (var p in all)
            {
                Console.WriteLine($"ID: {p.Id}, Номер: '{p.InventoryNumber}', ФИО: '{p.FullName}'");
            }
            return Content("Смотри консоль Visual Studio!");
        }
    }
}