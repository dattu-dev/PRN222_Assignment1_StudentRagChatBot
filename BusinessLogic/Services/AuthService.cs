using System.Text.RegularExpressions;
using BusinessLogic.DTOs;
using BusinessLogic.Validation;
using BusinessObjects.Entities;
using DataAcessLayer.Repositories;

namespace BusinessLogic.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<AuthenticatedUserDto> RegisterAsync(
        RegisterDto register,
        CancellationToken cancellationToken = default)
    {
        await ValidateRegisterAsync(register, cancellationToken);

        var user = new AppUser
        {
            UserName = register.UserName.Trim(),
            NormalizedUserName = Normalize(register.UserName),
            Email = register.Email.Trim(),
            NormalizedEmail = Normalize(register.Email),
            FullName = register.FullName.Trim(),
            PasswordHash = _passwordHasher.HashPassword(register.Password),
            Role = "Student",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddUserAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return MapAuthenticatedUser(user);
    }

    public async Task<AuthenticatedUserDto> CreateLecturerAsync(
        CreateLecturerDto dto,
        CancellationToken cancellationToken = default)
    {
        // Tái dụng validate bằng cách chuyển sang RegisterDto
        var asRegister = new RegisterDto(dto.UserName, dto.Email, dto.FullName, dto.Password, dto.ConfirmPassword);
        await ValidateRegisterAsync(asRegister, cancellationToken);

        var user = new AppUser
        {
            UserName = dto.UserName.Trim(),
            NormalizedUserName = Normalize(dto.UserName),
            Email = dto.Email.Trim(),
            NormalizedEmail = Normalize(dto.Email),
            FullName = dto.FullName.Trim(),
            PasswordHash = _passwordHasher.HashPassword(dto.Password),
            Role = "Lecturer",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddUserAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return MapAuthenticatedUser(user);
    }

    public async Task<AuthenticatedUserDto> LoginAsync(
        LoginDto login,
        CancellationToken cancellationToken = default)
    {
        ValidateLogin(login);

        AppUser? user = await _userRepository.GetByUserNameOrEmailAsync(
            login.UserNameOrEmail,
            cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(login.Password, user.PasswordHash))
        {
            throw new BusinessValidationException(
            [
                new ValidationError(string.Empty, "Tên đăng nhập/email hoặc mật khẩu không đúng.")
            ]);
        }

        return MapAuthenticatedUser(user);
    }

    public async Task<IReadOnlyList<UserListItemDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AppUser> users = await _userRepository.GetAllUsersAsync(cancellationToken);

        return users.Select(user => new UserListItemDto(
            user.UserId,
            user.UserName,
            user.Email,
            user.FullName,
            user.Role,
            user.IsActive,
            user.CreatedAt)).ToList();
    }

    public async Task<bool> UpdateUserRoleAsync(UpdateUserRoleDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.TargetUserId == dto.AdminUserId)
        {
            throw new BusinessValidationException(
            [
                new ValidationError(string.Empty, "Bạn không thể tự thay đổi quyền của chính mình.")
            ]);
        }

        AppUser? user = await _userRepository.GetByIdAsync(dto.TargetUserId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        if (dto.NewRole != "Admin" && dto.NewRole != "Lecturer" && dto.NewRole != "Student")
        {
            throw new BusinessValidationException(
            [
                new ValidationError(string.Empty, "Quyền không hợp lệ.")
            ]);
        }

        user.Role = dto.NewRole;
        await _userRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ResetUserPasswordAsync(ResetUserPasswordDto dto, CancellationToken cancellationToken = default)
    {
        AppUser? user = await _userRepository.GetByIdAsync(dto.TargetUserId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        var errors = new List<ValidationError>();
        ValidateText(errors, nameof(dto.NewPassword), dto.NewPassword, "Mật khẩu mới", 6, 100);
        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors);
        }

        user.PasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        await _userRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ValidateRegisterAsync(
        RegisterDto register,
        CancellationToken cancellationToken)
    {
        var errors = new List<ValidationError>();

        ValidateText(errors, nameof(register.UserName), register.UserName, "Tên đăng nhập", 3, 100);
        ValidateText(errors, nameof(register.FullName), register.FullName, "Họ tên", 2, 150);
        ValidateText(errors, nameof(register.Email), register.Email, "Email", 5, 256);
        ValidateText(errors, nameof(register.Password), register.Password, "Mật khẩu", 6, 100);

        if (!string.IsNullOrWhiteSpace(register.UserName) &&
            !Regex.IsMatch(register.UserName.Trim(), "^[a-zA-Z0-9_.-]+$"))
        {
            errors.Add(new ValidationError(nameof(register.UserName), "Tên đăng nhập chỉ được chứa chữ, số, dấu gạch dưới, dấu chấm hoặc dấu gạch ngang."));
        }

        if (!string.IsNullOrWhiteSpace(register.Email) &&
            !Regex.IsMatch(register.Email.Trim(), "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$"))
        {
            errors.Add(new ValidationError(nameof(register.Email), "Email không hợp lệ."));
        }

        if (!string.Equals(register.Password, register.ConfirmPassword, StringComparison.Ordinal))
        {
            errors.Add(new ValidationError(nameof(register.ConfirmPassword), "Xác nhận mật khẩu không khớp."));
        }

        if (!string.IsNullOrWhiteSpace(register.UserName) &&
            await _userRepository.GetByNormalizedUserNameAsync(Normalize(register.UserName), cancellationToken) is not null)
        {
            errors.Add(new ValidationError(nameof(register.UserName), "Tên đăng nhập đã tồn tại."));
        }

        if (!string.IsNullOrWhiteSpace(register.Email) &&
            await _userRepository.GetByNormalizedEmailAsync(Normalize(register.Email), cancellationToken) is not null)
        {
            errors.Add(new ValidationError(nameof(register.Email), "Email đã tồn tại."));
        }

        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors);
        }
    }

    private static void ValidateLogin(LoginDto login)
    {
        var errors = new List<ValidationError>();

        ValidateText(errors, nameof(login.UserNameOrEmail), login.UserNameOrEmail, "Tên đăng nhập hoặc email", 3, 256);
        ValidateText(errors, nameof(login.Password), login.Password, "Mật khẩu", 1, 100);

        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors);
        }
    }

    private static void ValidateText(
        ICollection<ValidationError> errors,
        string fieldName,
        string? value,
        string label,
        int minLength,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new ValidationError(fieldName, $"{label} là bắt buộc."));
            return;
        }

        string trimmedValue = value.Trim();

        if (trimmedValue.Length < minLength || trimmedValue.Length > maxLength)
        {
            errors.Add(new ValidationError(fieldName, $"{label} phải từ {minLength} đến {maxLength} ký tự."));
        }
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToUpperInvariant();
    }

    private static AuthenticatedUserDto MapAuthenticatedUser(AppUser user)
    {
        return new AuthenticatedUserDto(
            user.UserId,
            user.UserName,
            user.Email,
            user.FullName,
            user.Role);
    }
}
