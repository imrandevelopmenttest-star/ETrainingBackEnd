using ELearning.API.Authorization;
using ELearning.Application.DTOs.Checklist;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChecklistsController : ControllerBase
{
    private readonly IChecklistService _checklistService;

    public ChecklistsController(IChecklistService checklistService)
    {
        _checklistService = checklistService;
    }

    [HttpGet]
    [HasPermission("checklists.view")]
    public async Task<IActionResult> GetAll()
    {
        var checklists = await _checklistService.GetAllChecklistsAsync();
        return Ok(checklists);
    }

    [HttpGet("{id}")]
    [HasPermission("checklists.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var checklist = await _checklistService.GetChecklistByIdAsync(id);
        if (checklist == null)
            return NotFound();

        return Ok(checklist);
    }

    [HttpPost]
    [HasPermission("checklists.create")]
    public async Task<IActionResult> Create([FromBody] CreateChecklistDto dto)
    {
        var checklist = await _checklistService.CreateChecklistAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = checklist.Id }, checklist);
    }

    [HttpPut("{id}")]
    [HasPermission("checklists.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateChecklistDto dto)
    {
        var checklist = await _checklistService.UpdateChecklistAsync(id, dto);
        if (checklist == null)
            return NotFound();

        return Ok(checklist);
    }

    [HttpDelete("{id}")]
    [HasPermission("checklists.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _checklistService.DeleteChecklistAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpPost("{id}/trainings")]
    [HasPermission("checklists.edit")]
    public async Task<IActionResult> AddTrainings(Guid id, [FromBody] AddTrainingsToChecklistDto dto)
    {
        var result = await _checklistService.AddTrainingsToChecklistAsync(id, dto);
        if (!result)
            return NotFound();

        return Ok(new { message = "Trainings added successfully" });
    }

    [HttpDelete("{checklistId}/trainings/{trainingId}")]
    [HasPermission("checklists.edit")]
    public async Task<IActionResult> RemoveTraining(Guid checklistId, Guid trainingId)
    {
        var result = await _checklistService.RemoveTrainingFromChecklistAsync(checklistId, trainingId);
        if (!result)
            return NotFound();

        return NoContent();
    }
}
