using AzureTaskManagerApi.Models;
using System.ComponentModel.DataAnnotations;

namespace AzureTaskManagerApi.DTOs;

public record CreateTaskRequest(
    [Required, MinLength(1), MaxLength(200)]
    string Title,

    [MaxLength(1000)]
    string? Description,

    TaskPriority Priority = TaskPriority.Medium
);

public record UpdateTaskRequest(
    [Required, MinLength(1), MaxLength(200)]
    string Title,

    [MaxLength(1000)]
    string? Description,

    bool IsCompleted = false,
    TaskPriority Priority = TaskPriority.Medium
);

public record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    TaskPriority Priority,
    DateTime CreatedAt,
    DateTime? CompletedAt
);
