using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Services;

public class CurrentUserService:ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    private User CurrentUser =>
        (User)_httpContextAccessor.HttpContext!.Items["CurrentUser"]!;
    public int UserId => CurrentUser.Id;
    public string Username => CurrentUser.Name;
    public Role Role => CurrentUser.Role;
}