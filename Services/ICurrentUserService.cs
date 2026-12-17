
namespace SportBook.Api.Services;

public interface ICurrentUserService
{
    int UserId { get; }
    bool IsInRole(string role);
}
