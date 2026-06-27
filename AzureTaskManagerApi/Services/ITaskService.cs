using AzureTaskManagerApi.DTOs;
using AzureTaskManagerApi.Models;

namespace AzureTaskManagerApi.Services;

public interface ITaskService
{
    IEnumerable<TaskResponse> GetAll(bool? isCompleted = null, TaskPriority? priority = null);
    TaskResponse? GetById(Guid id);
    TaskResponse Create(CreateTaskRequest request);
    TaskResponse? Update(Guid id, UpdateTaskRequest request);
    bool Delete(Guid id);
}
