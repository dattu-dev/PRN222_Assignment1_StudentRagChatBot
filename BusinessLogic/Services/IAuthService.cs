using BusinessLogic.DTOs;

namespace BusinessLogic.Services;

public interface IAuthService
{
    Task<AuthenticatedUserDto> RegisterAsync(RegisterDto register, CancellationToken cancellationToken = default);

    Task<AuthenticatedUserDto> LoginAsync(LoginDto login, CancellationToken cancellationToken = default);

    Task<AuthenticatedUserDto> CreateLecturerAsync(CreateLecturerDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserListItemDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateUserRoleAsync(UpdateUserRoleDto dto, CancellationToken cancellationToken = default);

    Task<bool> ResetUserPasswordAsync(ResetUserPasswordDto dto, CancellationToken cancellationToken = default);
}
