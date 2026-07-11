using Microsoft.AspNetCore.Authorization; 
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

namespace TodoApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]  // ← requires JWT token
    public class TodosController : ControllerBase
    {
        private readonly  AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        public TodosController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Get logged-in user id from JWT
        private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var todos = await _db.TodoItems
                .Where(t => t.UserId == GetUserId())
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            // Sort by progress in memory after fetching
            var sorted = todos.OrderByDescending(t => t.CreatedAt)
                              .ThenByDescending(t => t.Progress)
                              .ToList();

            return Ok(sorted);
        }

        [HttpPost]
        public async Task<IActionResult> Create(TodoItem item)
        {
            item.UserId = GetUserId(); 
            _db.TodoItems.Add(item);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAll), new { id = item.Id }, item);

        }
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id,TodoItem updated)
        {
            var item = await _db.TodoItems.FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            if (item is null) return NotFound();

            item.Title = updated.Title;
            item.Description = updated.Description;
            item.Notes = updated.Notes;
            item.IsCompleted= updated.IsCompleted;
            item.Status = updated.Status;
            item.Progress = updated.Progress;
            item.ImagesJson = updated.ImagesJson;
            item.AttachmentsJson = updated.AttachmentsJson;
            item.LinksJson = updated.LinksJson;
            await _db.SaveChangesAsync();
            return Ok(item);
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item= await _db.TodoItems.FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());
            if(item is null) return NotFound();
            _db.TodoItems.Remove(item);
            await _db.SaveChangesAsync();
            return Ok();

        }

        // ── Upload image ──────────────────────────────────
        [HttpPost("{id}/upload")]
        public async Task<IActionResult> UploadFile(int id, IFormFile file)
        {
            var item = await _db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());

            if (item is null) return NotFound();
            if (file is null || file.Length == 0) return BadRequest("No file.");

            // ✅ Create uploads folder if not exists
            var uploadsFolder = Path.Combine(
                _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
                "uploads"
            );
            Directory.CreateDirectory(uploadsFolder);

            var ext = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await file.CopyToAsync(stream);

            // ✅ Build absolute URL using the actual request host
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var url = $"{baseUrl}/uploads/{fileName}";

            var isImage = file.ContentType.StartsWith("image/");

            var attachment = new AttachmentDto
            {
                Name = file.FileName,
                Url = url,
                Type = isImage ? "image" : "file",
                Size = file.Length,
                AddedAt = DateTime.UtcNow
            };

            if (isImage)
            {
                var images = JsonSerializer.Deserialize<List<AttachmentDto>>(item.ImagesJson) ?? new();
                images.Add(attachment);
                item.ImagesJson = JsonSerializer.Serialize(images);
            }
            else
            {
                var files = JsonSerializer.Deserialize<List<AttachmentDto>>(item.AttachmentsJson) ?? new();
                files.Add(attachment);
                item.AttachmentsJson = JsonSerializer.Serialize(files);
            }

            await _db.SaveChangesAsync();
            return Ok(attachment);
        }

        // ── Add link ──────────────────────────────────────
        [HttpPost("{id}/links")]
        public async Task<IActionResult> AddLink(int id, [FromBody] AttachmentDto link)
        {
            var item = await _db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());

            if (item is null) return NotFound();

            link.Type = "link";
            link.AddedAt = DateTime.UtcNow;

            var links = JsonSerializer.Deserialize<List<AttachmentDto>>(item.LinksJson) ?? [];
            links.Add(link);
            item.LinksJson = JsonSerializer.Serialize(links);

            await _db.SaveChangesAsync();
            return Ok(link);
        }

        // ── Remove image ──────────────────────────────────
        [HttpDelete("{id}/images")]
        public async Task<IActionResult> RemoveImage(int id, [FromQuery] string url)
        {
            var item = await _db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());

            if (item is null) return NotFound();

            var images = JsonSerializer.Deserialize<List<AttachmentDto>>(item.ImagesJson) ?? new();
            var toRemove = images.FirstOrDefault(i => i.Url == url);

            if (toRemove is not null)
            {
                images.Remove(toRemove);
                item.ImagesJson = JsonSerializer.Serialize(images);

                // ✅ Delete the physical file from disk
                TryDeletePhysicalFile(toRemove.Url);
            }

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ── Remove attachment ──────────────────────────────
        [HttpDelete("{id}/attachments")]
        public async Task<IActionResult> RemoveAttachment(int id, [FromQuery] string url)
        {
            var item = await _db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == GetUserId());

            if (item is null) return NotFound();

            var files = JsonSerializer.Deserialize<List<AttachmentDto>>(item.AttachmentsJson) ?? new();
            var toRemove = files.FirstOrDefault(f => f.Url == url);

            if (toRemove is not null)
            {
                files.Remove(toRemove);
                item.AttachmentsJson = JsonSerializer.Serialize(files);
                TryDeletePhysicalFile(toRemove.Url);
            }

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ── Helper: delete file from wwwroot/uploads ───────
        private void TryDeletePhysicalFile(string url)
        {
            try
            {
                var fileName = Path.GetFileName(new Uri(url).LocalPath);
                var uploadsFolder = Path.Combine(
                    _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
                    "uploads"
                );
                var filePath = Path.Combine(uploadsFolder, fileName);

                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }
            catch
            {
                // Ignore — if file is already gone, no problem
            }
        }
    }
}
