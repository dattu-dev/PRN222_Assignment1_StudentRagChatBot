using BusinessObjects.Entities;
using DataAcessLayer.Repositories;

namespace BusinessLogic.Services;

public sealed class LecturerCourseService : ILecturerCourseService
{
    private readonly ILecturerCourseRepository _lecturerCourseRepository;
    private readonly ISubjectRepository _subjectRepository;
    private readonly IUserRepository _userRepository;

    public LecturerCourseService(
        ILecturerCourseRepository lecturerCourseRepository,
        ISubjectRepository subjectRepository,
        IUserRepository userRepository)
    {
        _lecturerCourseRepository = lecturerCourseRepository;
        _subjectRepository = subjectRepository;
        _userRepository = userRepository;
    }

    public Task<IReadOnlyList<LecturerCourse>> GetAssignmentsForLecturerAsync(
        int lecturerId,
        CancellationToken cancellationToken = default)
    {
        return _lecturerCourseRepository.GetByLecturerIdAsync(lecturerId, cancellationToken);
    }

    public async Task<LecturerAssignmentSummaryDto> GetAllSubjectsWithAssignmentsAsync(
        int lecturerId,
        CancellationToken cancellationToken = default)
    {
        AppUser? lecturer = await _userRepository.GetByIdAsync(lecturerId, cancellationToken)
            ?? throw new InvalidOperationException($"Lecturer {lecturerId} not found.");

        IReadOnlyList<Subject> allSubjects = await _subjectRepository.GetAllSubjectsAsync(cancellationToken);
        IReadOnlyList<LecturerCourse> assignments = await _lecturerCourseRepository.GetByLecturerIdAsync(lecturerId, cancellationToken);

        var assignedDict = assignments.ToDictionary(a => a.SubjectId, a => a.AccessLevel);

        var subjectItems = allSubjects.Select(s => new SubjectAssignmentItemDto(
            s.SubjectId,
            s.Code,
            s.Name,
            assignedDict.TryGetValue(s.SubjectId, out string? level) ? level : null
        )).ToList();

        return new LecturerAssignmentSummaryDto(lecturerId, lecturer.FullName, subjectItems);
    }

    public Task SaveAssignmentsAsync(
        int lecturerId,
        IReadOnlyList<(int SubjectId, string AccessLevel)> newAssignments,
        CancellationToken cancellationToken = default)
    {
        return _lecturerCourseRepository.SaveAssignmentsAsync(lecturerId, newAssignments, cancellationToken);
    }
}
