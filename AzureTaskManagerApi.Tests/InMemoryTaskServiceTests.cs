using AzureTaskManagerApi.DTOs;
using AzureTaskManagerApi.Models;
using AzureTaskManagerApi.Services;

namespace AzureTaskManagerApi.Tests;

public class InMemoryTaskServiceTests
{
    // The service seeds 4 tasks: 1 completed (High), 1 open High, 1 open Medium, 1 open Low.
    private static InMemoryTaskService NewService() => new();

    // ---- GetAll ----

    [Fact]
    public void GetAll_NoFilter_ReturnsSeededTasks()
    {
        var all = NewService().GetAll().ToList();

        Assert.Equal(4, all.Count);
    }

    [Fact]
    public void GetAll_CompletedTrue_ReturnsOnlyCompleted()
    {
        var result = NewService().GetAll(isCompleted: true).ToList();

        Assert.Single(result);
        Assert.All(result, t => Assert.True(t.IsCompleted));
    }

    [Fact]
    public void GetAll_CompletedFalse_ReturnsOnlyOpen()
    {
        var result = NewService().GetAll(isCompleted: false).ToList();

        Assert.Equal(3, result.Count);
        Assert.All(result, t => Assert.False(t.IsCompleted));
    }

    [Fact]
    public void GetAll_PriorityFilter_ReturnsOnlyThatPriority()
    {
        var result = NewService().GetAll(priority: TaskPriority.High).ToList();

        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Equal(TaskPriority.High, t.Priority));
    }

    [Fact]
    public void GetAll_CombinedFilters_AreApplied()
    {
        var result = NewService().GetAll(isCompleted: false, priority: TaskPriority.High).ToList();

        var task = Assert.Single(result);
        Assert.Equal("Write unit tests", task.Title);
    }

    [Fact]
    public void GetAll_IsOrderedByPriorityDescending()
    {
        var priorities = NewService().GetAll().Select(t => (int)t.Priority).ToList();

        Assert.Equal(priorities.OrderByDescending(p => p), priorities);
    }

    // ---- GetById ----

    [Fact]
    public void GetById_ExistingId_ReturnsTask()
    {
        var service = NewService();
        var expected = service.GetAll().First();

        var actual = service.GetById(expected.Id);

        Assert.NotNull(actual);
        Assert.Equal(expected.Title, actual!.Title);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        Assert.Null(NewService().GetById(Guid.NewGuid()));
    }

    // ---- Create ----

    [Fact]
    public void Create_ReturnsNewOpenTaskWithGeneratedId()
    {
        var created = NewService().Create(new CreateTaskRequest("Write docs", "README", TaskPriority.Low));

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Write docs", created.Title);
        Assert.Equal("README", created.Description);
        Assert.Equal(TaskPriority.Low, created.Priority);
        Assert.False(created.IsCompleted);
        Assert.Null(created.CompletedAt);
        Assert.True((DateTime.UtcNow - created.CreatedAt) < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_AddsTaskToStore()
    {
        var service = NewService();

        var created = service.Create(new CreateTaskRequest("New task", null));

        Assert.Equal(5, service.GetAll().Count());
        Assert.NotNull(service.GetById(created.Id));
    }

    [Fact]
    public void Create_DefaultPriorityIsMedium()
    {
        var created = NewService().Create(new CreateTaskRequest("Default priority", null));

        Assert.Equal(TaskPriority.Medium, created.Priority);
    }

    [Fact]
    public void Create_ConcurrentCalls_DoNotLoseTasks()
    {
        var service = NewService();

        Parallel.For(0, 100, i => service.Create(new CreateTaskRequest($"Task {i}", null)));

        Assert.Equal(104, service.GetAll().Count());
    }

    // ---- Update ----

    [Fact]
    public void Update_ExistingTask_ChangesFields()
    {
        var service = NewService();
        var target = service.GetAll(isCompleted: false).First();

        var updated = service.Update(target.Id, new UpdateTaskRequest("Renamed", "New text", false, TaskPriority.Low));

        Assert.NotNull(updated);
        Assert.Equal("Renamed", updated!.Title);
        Assert.Equal("New text", updated.Description);
        Assert.Equal(TaskPriority.Low, updated.Priority);
        Assert.Equal("Renamed", service.GetById(target.Id)!.Title);
    }

    [Fact]
    public void Update_MarkCompleted_SetsCompletedAt()
    {
        var service = NewService();
        var target = service.GetAll(isCompleted: false).First();

        var updated = service.Update(target.Id, new UpdateTaskRequest(target.Title, target.Description, true, target.Priority));

        Assert.True(updated!.IsCompleted);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public void Update_AlreadyCompleted_KeepsOriginalCompletedAt()
    {
        var service = NewService();
        var done = service.GetAll(isCompleted: true).Single();

        var updated = service.Update(done.Id, new UpdateTaskRequest("Edited title", done.Description, true, done.Priority));

        Assert.Equal(done.CompletedAt, updated!.CompletedAt);
    }

    [Fact]
    public void Update_Reopen_ClearsCompletedAt()
    {
        var service = NewService();
        var done = service.GetAll(isCompleted: true).Single();

        var updated = service.Update(done.Id, new UpdateTaskRequest(done.Title, done.Description, false, done.Priority));

        Assert.False(updated!.IsCompleted);
        Assert.Null(updated.CompletedAt);
    }

    [Fact]
    public void Update_UnknownId_ReturnsNull()
    {
        var result = NewService().Update(Guid.NewGuid(), new UpdateTaskRequest("x", null));

        Assert.Null(result);
    }

    // ---- Delete ----

    [Fact]
    public void Delete_ExistingTask_ReturnsTrueAndRemovesIt()
    {
        var service = NewService();
        var target = service.GetAll().First();

        Assert.True(service.Delete(target.Id));
        Assert.Null(service.GetById(target.Id));
        Assert.Equal(3, service.GetAll().Count());
    }

    [Fact]
    public void Delete_UnknownId_ReturnsFalse()
    {
        Assert.False(NewService().Delete(Guid.NewGuid()));
    }

    [Fact]
    public void Delete_SameTaskTwice_SecondCallReturnsFalse()
    {
        var service = NewService();
        var target = service.GetAll().First();

        Assert.True(service.Delete(target.Id));
        Assert.False(service.Delete(target.Id));
    }
}
