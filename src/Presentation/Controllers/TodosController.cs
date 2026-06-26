using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Presentation.Utils;

namespace Presentation.Controllers;

// NOTE: No [Authorize], no header checks, no auth middleware anywhere in this backend.
// All auth/rate-limiting is enforced by Azure APIM in front of this service.
[ApiController]
[Route("todos")]
public class TodosController : ControllerBase
{
    private readonly ITodoService _todoService;

    public TodosController(ITodoService todoService)
    {
        _todoService = todoService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTodos(CancellationToken cancellationToken)
    {
        var result = await _todoService.GetAllAsync(cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return Ok(result.Value);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTodoById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _todoService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTodo([FromBody] CreateTodoRequest request, CancellationToken cancellationToken)
    {
        var result = await _todoService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return CreatedAtAction(nameof(GetTodoById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTodo([FromRoute] Guid id, [FromBody] UpdateTodoRequest request, CancellationToken cancellationToken)
    {
        var result = await _todoService.UpdateAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTodo([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _todoService.DeleteAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionErrorResult(this);
        }

        return NoContent();
    }
}
