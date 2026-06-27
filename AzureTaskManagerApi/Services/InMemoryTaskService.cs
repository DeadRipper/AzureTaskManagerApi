using AzureTaskManagerApi.DTOs;
using AzureTaskManagerApi.Models;
using System.Collections.Concurrent;

namespace AzureTaskManagerApi.Services;

/// <summary>
/// In-memory implementation of ITaskService.
/// Replace with a real database (e.g. Azure Cosmos DB or SQL) for production.
/// </summary>
public class InMemoryTaskService : ITaskService
{
    private readonly ConcurrentDictionary<Guid, TaskItem> _tasks = new();

    public InMemoryTaskService()
    {
        // Seed some sample data so the API isn't empty on first run
        var seedTasks = new[]
        {
            new TaskItem { Title = "Set up Azure Function App", Description = "Create and configure the Function App in Azure Portal", Priority = TaskPriority.High, IsCompleted = true, CompletedAt = DateTime.UtcNow.AddDays(-1) },
            new TaskItem { Title = "Write unit tests", Description = "Cover all service methods with xUnit tests", Priority = TaskPriority.High },
            new TaskItem { Title = "Connect to Cosmos DB", Description = "Replace in-memory store with Azure Cosmos DB", Priority = TaskPriority.Medium },
            new TaskItem { Title = "Set up CI/CD pipeline", Description = "Configure GitHub Actions for automatic deployment", Priority = TaskPriority.Low },
        };

        foreach (var task in seedTasks)
            _tasks[task.Id] = task;
    }

    public IEnumerable<TaskResponse> GetAll(bool? isCompleted = null, TaskPriority? priority = null)
    {
        var query = _tasks.Values.AsEnumerable();

        if (isCompleted.HasValue)
            query = query.Where(t => t.IsCompleted == isCompleted.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        return query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.CreatedAt)
            .Select(MapToResponse);
    }

    public TaskResponse? GetById(Guid id)
    {
        return _tasks.TryGetValue(id, out var task) ? MapToResponse(task) : null;
    }

    public TaskResponse Create(CreateTaskRequest request)
    {
        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority
        };

        _tasks[task.Id] = task;
        return MapToResponse(task);
    }

    public TaskResponse? Update(Guid id, UpdateTaskRequest request)
    {
        if (!_tasks.TryGetValue(id, out var existing))
            return null;

        existing.Title = request.Title;
        existing.Description = request.Description;
        existing.Priority = request.Priority;

        if (request.IsCompleted && !existing.IsCompleted)
            existing.CompletedAt = DateTime.UtcNow;
        else if (!request.IsCompleted)
            existing.CompletedAt = null;

        existing.IsCompleted = request.IsCompleted;

        _tasks[id] = existing;
        return MapToResponse(existing);
    }

    public bool Delete(Guid id)
    {
        return _tasks.TryRemove(id, out _);
    }

    private static TaskResponse MapToResponse(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.IsCompleted,
        task.Priority,
        task.CreatedAt,
        task.CompletedAt
    );
}
