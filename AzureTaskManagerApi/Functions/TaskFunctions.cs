using AzureTaskManagerApi.DTOs;
using AzureTaskManagerApi.Models;
using AzureTaskManagerApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AzureTaskManagerApi.Functions;

public class TaskFunctions
{
    private readonly ITaskService _taskService;
    private readonly ILogger<TaskFunctions> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public TaskFunctions(ITaskService taskService, ILogger<TaskFunctions> logger)
    {
        _taskService = taskService;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/tasks
    /// Optional query params: isCompleted=true|false, priority=0|1|2
    /// </summary>
    [Function("GetTasks")]
    public IActionResult GetTasks(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "tasks")] HttpRequest req)
    {
        _logger.LogInformation("GetTasks triggered");

        bool? isCompleted = null;
        TaskPriority? priority = null;

        if (bool.TryParse(req.Query["isCompleted"], out var completedVal))
            isCompleted = completedVal;

        if (int.TryParse(req.Query["priority"], out var priorityVal) && Enum.IsDefined(typeof(TaskPriority), priorityVal))
            priority = (TaskPriority)priorityVal;

        var tasks = _taskService.GetAll(isCompleted, priority);
        return new OkObjectResult(tasks);
    }

    /// <summary>
    /// GET /api/tasks/{id}
    /// </summary>
    [Function("GetTaskById")]
    public IActionResult GetTaskById(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "tasks/{id:guid}")] HttpRequest req,
        Guid id)
    {
        _logger.LogInformation("GetTaskById triggered for id: {Id}", id);

        var task = _taskService.GetById(id);
        if (task is null)
            return new NotFoundObjectResult(new { message = $"Task with id '{id}' not found." });

        return new OkObjectResult(task);
    }

    /// <summary>
    /// POST /api/tasks
    /// </summary>
    [Function("CreateTask")]
    public async Task<IActionResult> CreateTask(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "tasks")] HttpRequest req)
    {
        _logger.LogInformation("CreateTask triggered");

        CreateTaskRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<CreateTaskRequest>(req.Body, JsonOptions);
        }
        catch (JsonException)
        {
            return new BadRequestObjectResult(new { message = "Invalid JSON body." });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Title))
            return new BadRequestObjectResult(new { message = "Title is required." });

        if (request.Title.Length > 200)
            return new BadRequestObjectResult(new { message = "Title cannot exceed 200 characters." });

        var created = _taskService.Create(request);
        return new CreatedAtRouteResult(null, new { id = created.Id }, created);
    }

    /// <summary>
    /// PUT /api/tasks/{id}
    /// </summary>
    [Function("UpdateTask")]
    public async Task<IActionResult> UpdateTask(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "tasks/{id:guid}")] HttpRequest req,
        Guid id)
    {
        _logger.LogInformation("UpdateTask triggered for id: {Id}", id);

        UpdateTaskRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<UpdateTaskRequest>(req.Body, JsonOptions);
        }
        catch (JsonException)
        {
            return new BadRequestObjectResult(new { message = "Invalid JSON body." });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Title))
            return new BadRequestObjectResult(new { message = "Title is required." });

        var updated = _taskService.Update(id, request);
        if (updated is null)
            return new NotFoundObjectResult(new { message = $"Task with id '{id}' not found." });

        return new OkObjectResult(updated);
    }

    /// <summary>
    /// DELETE /api/tasks/{id}
    /// </summary>
    [Function("DeleteTask")]
    public IActionResult DeleteTask(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "tasks/{id:guid}")] HttpRequest req,
        Guid id)
    {
        _logger.LogInformation("DeleteTask triggered for id: {Id}", id);

        var deleted = _taskService.Delete(id);
        if (!deleted)
            return new NotFoundObjectResult(new { message = $"Task with id '{id}' not found." });

        return new NoContentResult();
    }

    /// <summary>
    /// GET /api/health
    /// Simple health check endpoint
    /// </summary>
    [Function("HealthCheck")]
    public IActionResult HealthCheck(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")] HttpRequest req)
    {
        return new OkObjectResult(new
        {
            status = "Healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}
