using TaskManager.API.DTOs;

namespace TaskManager.API.Services;

public interface ITaskService
{
    Task<IEnumerable<TaskDto>> GetTasksAsync(int userId);
    Task<TaskDto?> GetTaskByIdAsync(int id, int userId);
    Task<TaskDto> CreateTaskAsync(CreateTaskDto createTaskDto, int userId);
    Task<TaskDto?> UpdateTaskAsync(int id, UpdateTaskDto updateTaskDto, int userId);
    Task<bool> DeleteTaskAsync(int id, int userId);
}