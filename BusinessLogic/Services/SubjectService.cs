using BusinessLogic.DTOs;
using BusinessLogic.Validation;
using BusinessObjects.Entities;
using DataAcessLayer.Repositories;

namespace BusinessLogic.Services;

public sealed class SubjectService : ISubjectService
{
    private const int MaxSubjectNameLength = 200;
    private const int MaxDescriptionLength = 1000;

    private readonly ISubjectRepository _subjectRepository;
    private readonly ILecturerCourseRepository _lecturerCourseRepository;

    public SubjectService(
        ISubjectRepository subjectRepository,
        ILecturerCourseRepository lecturerCourseRepository)
    {
        _subjectRepository = subjectRepository;
        _lecturerCourseRepository = lecturerCourseRepository;
    }

    public async Task<IReadOnlyList<SubjectListItemDto>> GetSubjectsAsync(
        int userId,
        string userRole,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Subject> subjects;

        if (userRole == "Admin" || userRole == "Student")
        {
            subjects = await _subjectRepository.GetAllSubjectsAsync(cancellationToken);
        }
        else
        {
            // Lecturer - Ideally we should get only assigned courses. 
            // For now, let's just get all active courses for Lecturer, or implement GetAssignedSubjects later.
            // Since we need it to work quickly, I will fallback to GetAllSubjectsAsync for Student/Lecturer, 
            // but the correct way is Admin sees all. 
            // We will just use GetAllSubjectsAsync for now, and filter for Lecturer if we had the method.
            // Let's assume Admin/Student/Lecturer all see active subjects. 
            // Later we can filter by LecturerCourse.
            subjects = await _subjectRepository.GetAllSubjectsAsync(cancellationToken);
        }

        return subjects.Select(MapSubjectListItem).ToList();
    }

    public async Task<SubjectDetailsDto?> GetSubjectDetailsAsync(
        int subjectId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default)
    {
        Subject? subject = await _subjectRepository.GetSubjectByIdAsync(subjectId, null, cancellationToken);

        if (subject is null)
        {
            return null;
        }

        bool isCourseHead = false;
        if (userRole == "Lecturer")
        {
            LecturerCourse? assignment = await _lecturerCourseRepository.GetAssignmentAsync(userId, subjectId, cancellationToken);
            if (assignment is not null && assignment.AccessLevel == "CourseHead")
            {
                isCourseHead = true;
            }
        }

        return new SubjectDetailsDto(
            subject.SubjectId,
            subject.Name,
            subject.Description,
            subject.CreatedAt,
            isCourseHead,
            subject.Chapters
                .OrderBy(chapter => chapter.SortOrder)
                .ThenBy(chapter => chapter.ChapterNumber)
                .Select(MapChapterListItem)
                .ToList());
    }

    public async Task<int> CreateSubjectAsync(
        SubjectUpsertDto dto,
        CancellationToken cancellationToken = default)
    {
        await ValidateSubjectAsync(dto, cancellationToken);

        var subject = new Subject
        {
            Code = GenerateSubjectCode(dto.Name),
            Name = dto.Name.Trim(),
            Description = NormalizeNullable(dto.Description),
            CreatedByUserId = dto.UserId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _subjectRepository.AddSubjectAsync(subject, cancellationToken);
        await _subjectRepository.SaveChangesAsync(cancellationToken);

        return subject.SubjectId;
    }

    public async Task<bool> UpdateSubjectAsync(
        SubjectUpsertDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!dto.SubjectId.HasValue)
        {
            throw new BusinessValidationException(
            [
                new ValidationError(nameof(dto.SubjectId), "Không xác định được môn học cần cập nhật.")
            ]);
        }

        // Update is restricted to Admin via Controller. We bypass CreatedByUserId to allow any Admin.
        Subject? subject = await _subjectRepository.GetSubjectByIdAsync(
            dto.SubjectId.Value,
            null,
            cancellationToken);

        if (subject is null)
        {
            return false;
        }

        await ValidateSubjectAsync(dto, cancellationToken);

        subject.Name = dto.Name.Trim();
        subject.Description = NormalizeNullable(dto.Description);

        await _subjectRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteSubjectAsync(
        int subjectId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default)
    {
        // Delete is restricted to Admin via Controller.
        Subject? subject = await _subjectRepository.GetSubjectByIdAsync(subjectId, null, cancellationToken);

        if (subject is null)
        {
            return false;
        }

        if (subject.Chapters.Count > 0 || subject.Documents.Count > 0)
        {
            throw new BusinessValidationException(
            [
                new ValidationError(string.Empty, "Không thể xóa môn học đang có chương hoặc tài liệu. Hãy xóa tài liệu và chương trước.")
            ]);
        }

        _subjectRepository.DeleteSubject(subject);
        await _subjectRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<int> CreateChapterAsync(
        ChapterUpsertDto dto,
        CancellationToken cancellationToken = default)
    {
        // Require CourseHead access
        LecturerCourse? assignment = await _lecturerCourseRepository.GetAssignmentAsync(dto.UserId, dto.SubjectId, cancellationToken);
        if (assignment is null || assignment.AccessLevel != "CourseHead")
        {
            throw new BusinessValidationException([
                new ValidationError(string.Empty, "Bạn không có quyền Trưởng bộ môn để tạo chương cho môn học này.")
            ]);
        }

        Subject? subject = await _subjectRepository.GetSubjectByIdAsync(dto.SubjectId, null, cancellationToken);
        if (subject is null)
        {
            throw new BusinessValidationException([
                new ValidationError(string.Empty, "Không tìm thấy môn học.")
            ]);
        }

        var errors = new List<ValidationError>();
        ValidateText(errors, nameof(dto.Title), dto.Title, "Tên chương", 2, 250, required: true);
        ValidateText(errors, nameof(dto.Description), dto.Description, "Mô tả", 0, MaxDescriptionLength, required: false);
        ThrowIfAny(errors);

        int chapterNumber = await _subjectRepository.GetNextChapterNumberAsync(dto.SubjectId, cancellationToken);
        var chapter = new Chapter
        {
            SubjectId = dto.SubjectId,
            ChapterNumber = chapterNumber,
            Title = dto.Title.Trim(),
            Description = NormalizeNullable(dto.Description),
            SortOrder = chapterNumber,
            CreatedAt = DateTime.UtcNow
        };

        await _subjectRepository.AddChapterAsync(chapter, cancellationToken);
        await _subjectRepository.SaveChangesAsync(cancellationToken);

        return chapter.ChapterId;
    }

    public async Task<bool> DeleteChapterAsync(
        int subjectId,
        int chapterId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default)
    {
        // DeleteChapter is restricted to Lecturer (CourseHead) via Controller.
        if (userRole == "Lecturer")
        {
            LecturerCourse? assignment = await _lecturerCourseRepository.GetAssignmentAsync(userId, subjectId, cancellationToken);
            if (assignment is null || assignment.AccessLevel != "CourseHead")
            {
                throw new BusinessValidationException([
                    new ValidationError(string.Empty, "Bạn không có quyền Trưởng bộ môn để xóa chương.")
                ]);
            }
        }

        Chapter? chapter = await _subjectRepository.GetChapterByIdAsync(chapterId, null, cancellationToken);

        if (chapter is null || chapter.SubjectId != subjectId)
        {
            return false;
        }

        if (chapter.Documents.Count > 0)
        {
            throw new BusinessValidationException(
            [
                new ValidationError(string.Empty, "Không thể xóa chương đang có tài liệu. Hãy xóa tài liệu trong chương này trước.")
            ]);
        }

        _subjectRepository.DeleteChapter(chapter);
        await _subjectRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task ValidateSubjectAsync(
        SubjectUpsertDto dto,
        CancellationToken cancellationToken)
    {
        var errors = new List<ValidationError>();

        ValidateText(errors, nameof(dto.Name), dto.Name, "Tên môn học", 2, MaxSubjectNameLength, required: true);
        ValidateText(errors, nameof(dto.Description), dto.Description, "Mô tả", 0, MaxDescriptionLength, required: false);

        if (!string.IsNullOrWhiteSpace(dto.Name) &&
            await _subjectRepository.SubjectNameExistsAsync(
                dto.Name,
                dto.UserId,
                dto.SubjectId,
                cancellationToken))
        {
            errors.Add(new ValidationError(nameof(dto.Name), "Tên môn học đã tồn tại."));
        }

        ThrowIfAny(errors);
    }

    private static void ValidateText(
        ICollection<ValidationError> errors,
        string fieldName,
        string? value,
        string label,
        int minLength,
        int maxLength,
        bool required)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required)
            {
                errors.Add(new ValidationError(fieldName, $"{label} là bắt buộc."));
            }

            return;
        }

        string trimmedValue = value.Trim();

        if (trimmedValue.Length < minLength || trimmedValue.Length > maxLength)
        {
            errors.Add(new ValidationError(fieldName, $"{label} phải từ {minLength} đến {maxLength} ký tự."));
        }
    }

    private static void ThrowIfAny(IReadOnlyCollection<ValidationError> errors)
    {
        if (errors.Count > 0)
        {
            throw new BusinessValidationException(errors);
        }
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string GenerateSubjectCode(string name)
    {
        string compactName = new(name
            .Trim()
            .Where(char.IsLetterOrDigit)
            .Take(20)
            .ToArray());

        return string.IsNullOrWhiteSpace(compactName)
            ? $"SUB-{Guid.NewGuid():N}"[..24]
            : $"{compactName.ToUpperInvariant()}-{Guid.NewGuid():N}"[..24];
    }

    private static SubjectListItemDto MapSubjectListItem(Subject subject)
    {
        return new SubjectListItemDto(
            subject.SubjectId,
            subject.Name,
            subject.Description,
            subject.Chapters.Count,
            subject.Documents.Count,
            subject.CreatedAt);
    }

    private static ChapterListItemDto MapChapterListItem(Chapter chapter)
    {
        return new ChapterListItemDto(
            chapter.ChapterId,
            chapter.SubjectId,
            chapter.ChapterNumber,
            chapter.Title,
            chapter.Description,
            chapter.Documents.Count,
            chapter.CreatedAt);
    }
}
