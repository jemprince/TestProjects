using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyProject.Data;

namespace MyProject.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TodosController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<TodosController> _logger;

    public TodosController(ApplicationDbContext db, ILogger<TodosController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get() =>
        Ok(await _db.Todos.ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(TodoItem todo)
    {
        if (todo == null) return BadRequest("Todo item cannot be null");
        if (string.IsNullOrEmpty(todo.Title)) return BadRequest("Title is required");
        
        try {
            // Ensure DateAdded is set server-side
            todo.DateAdded = DateTime.UtcNow;
            _db.Todos.Add(todo);
            await _db.SaveChangesAsync();
            return Ok(todo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating todo item");
            return StatusCode(500, "An error occurred while saving the todo item");
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, TodoItem todo)
    {
        if (todo == null) return BadRequest("Todo item cannot be null");
        if (string.IsNullOrEmpty(todo.Title)) return BadRequest("Title is required");
        
        try {
            var existing = await _db.Todos.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Title = todo.Title;
            existing.IsDone = todo.IsDone;
            existing.Priority = todo.Priority;
            if (todo.IsDone && existing.DateCompleted == null)
                existing.DateCompleted = DateTime.UtcNow;
            else if (!todo.IsDone)
                existing.DateCompleted = null;

            await _db.SaveChangesAsync();
            return Ok(existing);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating todo item {Id}", id);
            return StatusCode(500, "An error occurred while updating the todo item");
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try {
            var existing = await _db.Todos.FindAsync(id);
            if (existing == null) return NotFound();

            _db.Todos.Remove(existing);
            await _db.SaveChangesAsync();
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting todo item {Id}", id);
            return StatusCode(500, "An error occurred while deleting the todo item");
        }
    }
}
