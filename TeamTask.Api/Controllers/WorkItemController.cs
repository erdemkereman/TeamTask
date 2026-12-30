using Microsoft.AspNetCore.Mvc;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Controllers;

[ApiController]
[Route("api/workitems")]
public class WorkItemController : ControllerBase
{
    private readonly IWorkItemService _workItemService;

    public WorkItemController(IWorkItemService workItemService)
    {
        _workItemService = workItemService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] WorkItemQueryDto query)
    {
        var workItems = await _workItemService.GetAllAsync(query);

        return Ok(workItems);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var workItem = await _workItemService.GetByIdAsync(id);

        return Ok(workItem);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateWorkItemDto dto)
    {
        var workItem = await _workItemService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = workItem.Id },
            workItem);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateWorkItemDto dto)
    {
        var workItem = await _workItemService.UpdateAsync(id, dto);

        return Ok(workItem);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _workItemService.DeleteAsync(id);

        return NoContent();
    }
    
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id, UpdateWorkItemStatusDto dto)
    {
        var workItem = await _workItemService.UpdateStatusAsync(id, dto);

        return Ok(workItem);
    }
    
    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> GetStatusHistory(int id)
    {
        var histories = await _workItemService
            .GetStatusHistoryAsync(id);

        return Ok(histories);
    }
}