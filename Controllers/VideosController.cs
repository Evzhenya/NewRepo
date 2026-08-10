using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [Authorize]
    public class VideosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<VideosController> _logger;

        public VideosController(ApplicationDbContext context, ILogger<VideosController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ============================================================
        // ВСПОМОГАТЕЛЬНЫЙ МЕТОД - ОПРЕДЕЛЕНИЕ ДЛИТЕЛЬНОСТИ ВИДЕО
        // ============================================================
        private string GetVideoDuration(byte[] videoData)
        {
            try
            {
                // Создаем временный файл для NAudio
                string tempFile = Path.GetTempFileName() + ".mp4";
                System.IO.File.WriteAllBytes(tempFile, videoData);

                try
                {
                    using var reader = new MediaFoundationReader(tempFile);
                    var duration = reader.TotalTime;
                    return duration.ToString(@"hh\:mm\:ss");
                }
                finally
                {
                    // Удаляем временный файл
                    if (System.IO.File.Exists(tempFile))
                        System.IO.File.Delete(tempFile);
                }
            }
            catch
            {
                try
                {
                    // Пробуем через Mp3FileReader (для аудио)
                    string tempFile = Path.GetTempFileName() + ".mp3";
                    System.IO.File.WriteAllBytes(tempFile, videoData);

                    try
                    {
                        using var reader = new Mp3FileReader(tempFile);
                        var duration = reader.TotalTime;
                        return duration.ToString(@"hh\:mm\:ss");
                    }
                    finally
                    {
                        if (System.IO.File.Exists(tempFile))
                            System.IO.File.Delete(tempFile);
                    }
                }
                catch
                {
                    return "00:00:00";
                }
            }
        }

        // ============================================================
        // GET: Videos - СПИСОК ВСЕХ ВИДЕО
        // ============================================================
        public async Task<IActionResult> Index(string? searchString)
        {
            try
            {
                ViewData["CurrentFilter"] = searchString;

                var videos = from v in _context.Videos
                             .Include(v => v.Person)
                             select v;

                if (!string.IsNullOrEmpty(searchString))
                {
                    videos = videos.Where(v =>
                        v.Title.Contains(searchString) ||
                        (v.Description != null && v.Description.Contains(searchString)) ||
                        (v.PersonFullName != null && v.PersonFullName.Contains(searchString))
                    );
                }

                var result = await videos.OrderBy(v => v.Title).ToListAsync();
                ViewBag.IsAdmin = User.IsInRole("Admin");
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка видео");
                TempData["Error"] = "Ошибка при загрузке данных";
                return View(new List<Video>());
            }
        }

        // ============================================================
        // GET: Videos/Details/5 - ПРОСМОТР ВИДЕО
        // ============================================================
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var video = await _context.Videos
                    .Include(v => v.Person)
                    .FirstOrDefaultAsync(v => v.Id == id);

                if (video == null)
                    return NotFound();

                ViewBag.IsAdmin = User.IsInRole("Admin");
                return View(video);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении видео ID {id}");
                TempData["Error"] = "Ошибка при загрузке данных";
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================================================
        // GET: Videos/Create - ФОРМА ДОБАВЛЕНИЯ
        // ============================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Persons = await _context.Persons
                .Where(p => !string.IsNullOrEmpty(p.FullName))
                .OrderBy(p => p.FullName)
                .ToListAsync();
            return View(new Video());
        }

        // ============================================================
        // POST: Videos/Create - СОХРАНЕНИЕ НОВОГО ВИДЕО
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Video video, IFormFile? videoFile)
        {
            try
            {
                Console.WriteLine($"========== СОЗДАНИЕ ВИДЕО ==========");
                Console.WriteLine($"Title: '{video.Title}'");
                Console.WriteLine($"PersonId: '{video.PersonId}'");

                if (!ModelState.IsValid)
                {
                    ViewBag.Persons = await _context.Persons
                        .Where(p => !string.IsNullOrEmpty(p.FullName))
                        .OrderBy(p => p.FullName)
                        .ToListAsync();
                    return View(video);
                }

                if (string.IsNullOrWhiteSpace(video.Title))
                {
                    ModelState.AddModelError("Title", "Название обязательно");
                    ViewBag.Persons = await _context.Persons
                        .Where(p => !string.IsNullOrEmpty(p.FullName))
                        .OrderBy(p => p.FullName)
                        .ToListAsync();
                    return View(video);
                }

                // ===== ОБРАБОТКА ВИДЕО ФАЙЛА =====
                if (videoFile != null && videoFile.Length > 0)
                {
                    try
                    {
                        if (videoFile.Length > 500 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Файл слишком большой. Максимум 500 МБ.");
                            ViewBag.Persons = await _context.Persons
                                .Where(p => !string.IsNullOrEmpty(p.FullName))
                                .OrderBy(p => p.FullName)
                                .ToListAsync();
                            return View(video);
                        }

                        using var ms = new MemoryStream();
                        await videoFile.CopyToAsync(ms);
                        video.VideoData = ms.ToArray();
                        video.FileName = videoFile.FileName;

                        // ===== АВТООПРЕДЕЛЕНИЕ ДЛИТЕЛЬНОСТИ =====
                        video.Duration = GetVideoDuration(video.VideoData);
                        Console.WriteLine($"Длительность определена: {video.Duration}");

                        Console.WriteLine($"Видео загружено: {videoFile.Length} байт");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка видео: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке видео");
                        ViewBag.Persons = await _context.Persons
                            .Where(p => !string.IsNullOrEmpty(p.FullName))
                            .OrderBy(p => p.FullName)
                            .ToListAsync();
                        return View(video);
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Видео файл обязателен");
                    ViewBag.Persons = await _context.Persons
                        .Where(p => !string.IsNullOrEmpty(p.FullName))
                        .OrderBy(p => p.FullName)
                        .ToListAsync();
                    return View(video);
                }

                // ===== ПРИВЯЗКА К СОТРУДНИКУ =====
                if (video.PersonId.HasValue)
                {
                    var person = await _context.Persons.FindAsync(video.PersonId.Value);
                    if (person != null)
                    {
                        video.PersonFullName = person.FullName;
                        person.Video = video.Title;
                        Console.WriteLine($"Видео привязано к сотруднику: {person.FullName}");
                    }
                }

                _context.Videos.Add(video);
                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Видео '{video.Title}' создано");
                TempData["Success"] = $"Видео '{video.Title}' успешно добавлено!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА: {ex.Message}");
                Console.WriteLine($"СТЕК: {ex.StackTrace}");
                ModelState.AddModelError("", $"Ошибка: {ex.Message}");
                ViewBag.Persons = await _context.Persons
                    .Where(p => !string.IsNullOrEmpty(p.FullName))
                    .OrderBy(p => p.FullName)
                    .ToListAsync();
                return View(video);
            }
        }

        // ============================================================
        // GET: Videos/Edit/5 - ФОРМА РЕДАКТИРОВАНИЯ
        // ============================================================
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var video = await _context.Videos.FindAsync(id);
                if (video == null)
                    return NotFound();

                ViewBag.Persons = await _context.Persons
                    .Where(p => !string.IsNullOrEmpty(p.FullName))
                    .OrderBy(p => p.FullName)
                    .ToListAsync();
                return View(video);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка редактирования видео ID {id}");
                TempData["Error"] = "Ошибка при загрузке данных";
                return RedirectToAction(nameof(Index));
            }
        }

        // ============================================================
        // POST: Videos/Edit/5 - СОХРАНЕНИЕ ИЗМЕНЕНИЙ
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Video video, IFormFile? videoFile)
        {
            if (id != video.Id)
                return NotFound();

            try
            {
                Console.WriteLine($"========== РЕДАКТИРОВАНИЕ ВИДЕО ID {id} ==========");

                var existingVideo = await _context.Videos.FindAsync(id);
                if (existingVideo == null)
                    return NotFound();

                var oldPersonId = existingVideo.PersonId;

                existingVideo.Title = video.Title;
                existingVideo.Description = video.Description;
                existingVideo.PersonId = video.PersonId;

                // ===== ОБНОВЛЕНИЕ ВИДЕО ФАЙЛА =====
                if (videoFile != null && videoFile.Length > 0)
                {
                    try
                    {
                        if (videoFile.Length > 500 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Файл слишком большой. Максимум 500 МБ.");
                            ViewBag.Persons = await _context.Persons
                                .Where(p => !string.IsNullOrEmpty(p.FullName))
                                .OrderBy(p => p.FullName)
                                .ToListAsync();
                            return View(video);
                        }

                        using var ms = new MemoryStream();
                        await videoFile.CopyToAsync(ms);
                        existingVideo.VideoData = ms.ToArray();
                        existingVideo.FileName = videoFile.FileName;

                        // ===== АВТООПРЕДЕЛЕНИЕ ДЛИТЕЛЬНОСТИ ПРИ ЗАМЕНЕ =====
                        existingVideo.Duration = GetVideoDuration(existingVideo.VideoData);
                        Console.WriteLine($"Длительность обновлена: {existingVideo.Duration}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка видео: {ex.Message}");
                        ModelState.AddModelError("", "Ошибка при загрузке видео");
                        ViewBag.Persons = await _context.Persons
                            .Where(p => !string.IsNullOrEmpty(p.FullName))
                            .OrderBy(p => p.FullName)
                            .ToListAsync();
                        return View(video);
                    }
                }

                // ===== ОБНОВЛЕНИЕ ПРИВЯЗКИ К СОТРУДНИКУ =====
                if (oldPersonId.HasValue)
                {
                    var oldPerson = await _context.Persons.FindAsync(oldPersonId.Value);
                    if (oldPerson != null && oldPerson.Video == existingVideo.Title)
                    {
                        oldPerson.Video = null;
                    }
                }

                if (video.PersonId.HasValue)
                {
                    var person = await _context.Persons.FindAsync(video.PersonId.Value);
                    if (person != null)
                    {
                        existingVideo.PersonFullName = person.FullName;
                        person.Video = video.Title;
                        Console.WriteLine($"Видео привязано к сотруднику: {person.FullName}");
                    }
                }
                else
                {
                    existingVideo.PersonFullName = null;
                }

                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Видео ID {id} обновлено");
                TempData["Success"] = $"Видео '{existingVideo.Title}' успешно обновлено!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ОШИБКА: {ex.Message}");
                Console.WriteLine($"СТЕК: {ex.StackTrace}");
                ModelState.AddModelError("", $"Ошибка: {ex.Message}");
                ViewBag.Persons = await _context.Persons
                    .Where(p => !string.IsNullOrEmpty(p.FullName))
                    .OrderBy(p => p.FullName)
                    .ToListAsync();
                return View(video);
            }
        }

        // ============================================================
        // POST: Videos/Delete/5 - УДАЛЕНИЕ ВИДЕО
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var video = await _context.Videos.FindAsync(id);
                if (video != null)
                {
                    if (video.PersonId.HasValue)
                    {
                        var person = await _context.Persons.FindAsync(video.PersonId.Value);
                        if (person != null && person.Video == video.Title)
                        {
                            person.Video = null;
                        }
                    }

                    _context.Videos.Remove(video);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Видео '{video.Title}' удалено!";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка удаления видео ID {id}");
                TempData["Error"] = $"Ошибка: {ex.Message}";
            }
            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // GET: Videos/GetVideo/5 - ПОЛУЧЕНИЕ ВИДЕО
        // ============================================================
        [HttpGet]
        public IActionResult GetVideo(int id)
        {
            try
            {
                var video = _context.Videos.Find(id);
                if (video?.VideoData == null)
                    return NotFound();

                return File(video.VideoData, "video/mp4");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении видео ID {id}");
                return NotFound();
            }
        }

        // ============================================================
        // GET: Videos/GetVideoByPerson - ПОЛУЧЕНИЕ ВИДЕО ПО СОТРУДНИКУ
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetVideoByPerson(int personId)
        {
            try
            {
                var video = await _context.Videos
                    .Where(v => v.PersonId == personId)
                    .FirstOrDefaultAsync();

                if (video == null)
                {
                    return Json(new { success = false, message = "Видео не найдено" });
                }

                return Json(new { success = true, videoId = video.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении видео по сотруднику ID {personId}");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ============================================================
        // GET: Videos/GetPersons - ПОЛУЧЕНИЕ СПИСКА СОТРУДНИКОВ
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetPersons()
        {
            var persons = await _context.Persons
                .Where(p => !string.IsNullOrEmpty(p.FullName))
                .OrderBy(p => p.FullName)
                .Select(p => new { id = p.Id, name = p.FullName })
                .ToListAsync();

            return Json(persons);
        }
    }
}