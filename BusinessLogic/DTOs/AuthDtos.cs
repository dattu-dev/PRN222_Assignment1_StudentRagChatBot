namespace BusinessLogic.DTOs;

public sealed record LoginDto(
    string UserNameOrEmail,
    string Password);

public sealed record RegisterDto(
    string UserName,
    string Email,
    string FullName,
    string Password,
    string ConfirmPassword);

/// <summary>Dùng bởi Admin để tạo tài khoản Giảng viên.</summary>
public sealed record CreateLecturerDto(
    string UserName,
    string Email,
    string FullName,
    string Password,
    string ConfirmPassword);

public sealed record AuthenticatedUserDto(
    int UserId,
    string UserName,
    string Email,
    string FullName,
    string Role);

public sealed record UserListItemDto(
    int UserId,
    string UserName,
    string Email,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedAt);

public sealed record UpdateUserRoleDto(
    int TargetUserId,
    int AdminUserId,
    string NewRole);

public sealed record ResetUserPasswordDto(
    int TargetUserId,
    int AdminUserId,
    string NewPassword);
