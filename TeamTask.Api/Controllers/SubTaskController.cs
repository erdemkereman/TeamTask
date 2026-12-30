using Microsoft.AspNetCore.Mvc;
using TeamTask.Api.DTOs;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Controllers;

[ApiController]
[Route("api/workitems/{workItemId:int}/subtasks")]
public class SubTaskController : ControllerBase
{
    private readonly ISubTaskService _subTaskService;

    public SubTaskController(ISubTaskService subTaskService)
    {
        _subTaskService = subTaskService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(int workItemId)
    {
        var subTasks = await _subTaskService.GetAllAsync(workItemId);

        return Ok(subTasks);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        int workItemId, CreateSubTaskDto dto)
    {
        var subTask = await _subTaskService.CreateAsync(workItemId, dto);

        return StatusCode(StatusCodes.Status201Created, subTask);
    }

    [HttpPatch("{subTaskId:int}/complete")]
    public async Task<IActionResult> Complete(
        int workItemId, int subTaskId)
    {
        var subTask = await _subTaskService
            .CompleteAsync(workItemId, subTaskId);

        return Ok(subTask);
    }
}