using TeamTask.Api.Enums;

namespace TeamTask.Api.Interfaces;

public interface ICurrentUserService
{
    int UserId { get; }
    string Username { get; }
    Role Role { get; }
}