using TaskManager.API.Models;

namespace TaskManager.API.DTOs;

public record TaskDto(
    int Id,
    string Title,
    string? Description,
    bool IsCompleted,
    Priority Priority,
    DateTime CreatedAt,
    DateTime? DueDate
);

public record CreateTaskDto(
    string Title,
    string? Description,
    Priority Priority = Priority.Medium,
    DateTime? DueDate = null
);

public record UpdateTaskDto(
    string? Title,
    string? Description,
    bool? IsCompleted,
    Priority? Priority,
    DateTime? DueDate
);