using BusinessObjects.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAcessLayer.Repositories;

public sealed class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _context;

    public DocumentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Document>> GetDocumentsAsync(
        int? subjectId,
        int? chapterId,
        string? searchTerm,
        int? uploadedByUserId,
        int? lecturerAssignedUserId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Document> query = _context.Documents
            .AsNoTracking()
            .Include(document => document.Subject)
            .Include(document => document.Chapter)
            .Include(document => document.UploadedByUser);

        if (subjectId.HasValue)
        {
            query = query.Where(document => document.SubjectId == subjectId.Value);
        }

        if (chapterId.HasValue)
        {
            query = query.Where(document => document.ChapterId == chapterId.Value);
        }

        if (uploadedByUserId.HasValue)
        {
            query = query.Where(document => document.UploadedByUserId == uploadedByUserId.Value);
        }

        if (lecturerAssignedUserId.HasValue)
        {
            query = query.Where(document => document.Subject.LecturerCourses.Any(lc => lc.UserId == lecturerAssignedUserId.Value));
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string keyword = searchTerm.Trim();
            query = query.Where(document =>
                document.Title.Contains(keyword) ||
                document.OriginalFileName.Contains(keyword) ||
                (document.Description != null && document.Description.Contains(keyword)));
        }

        return await query
            .OrderByDescending(document => document.UploadedAt)
            .ThenByDescending(document => document.DocumentId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Document?> GetDocumentByIdAsync(
        int documentId,
        bool includeChunks,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Document> query = _context.Documents
            .Include(document => document.Subject)
            .Include(document => document.Chapter)
            .Include(document => document.UploadedByUser);

        if (includeChunks)
        {
            query = query.Include(document => document.DocumentChunks);
        }

        return await query.FirstOrDefaultAsync(
            document => document.DocumentId == documentId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Subject>> GetSubjectsAsync(
        int userId,
        bool isCourseHeadOnly = false,
        bool isLecturerAssignedOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (isCourseHeadOnly)
        {
            return await _context.LecturerCourses
                .AsNoTracking()
                .Include(lc => lc.Subject)
                .Where(lc => lc.UserId == userId && lc.AccessLevel == "CourseHead" && lc.Subject.IsActive)
                .Select(lc => lc.Subject)
                .OrderBy(s => s.Code)
                .ToListAsync(cancellationToken);
        }

        if (isLecturerAssignedOnly)
        {
            return await _context.LecturerCourses
                .AsNoTracking()
                .Include(lc => lc.Subject)
                .Where(lc => lc.UserId == userId && lc.Subject.IsActive)
                .Select(lc => lc.Subject)
                .OrderBy(s => s.Code)
                .ToListAsync(cancellationToken);
        }

        return await _context.Subjects
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Code)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Chapter>> GetChaptersAsync(
        int? subjectId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Chapter> query = _context.Chapters
            .AsNoTracking()
            .Include(chapter => chapter.Subject)
            .Where(chapter => chapter.Subject.CreatedByUserId == userId);

        if (subjectId.HasValue)
        {
            query = query.Where(chapter => chapter.SubjectId == subjectId.Value);
        }

        return await query
            .OrderBy(chapter => chapter.Subject.Code)
            .ThenBy(chapter => chapter.SortOrder)
            .ThenBy(chapter => chapter.ChapterNumber)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> SubjectExistsAsync(
        int subjectId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Subjects
            .AsNoTracking()
            .AnyAsync(
                subject => subject.SubjectId == subjectId &&
                           subject.CreatedByUserId == userId &&
                           subject.IsActive,
                cancellationToken);
    }

    public Task<Chapter?> GetChapterByIdAsync(
        int chapterId,
        int? userId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Chapter> query = _context.Chapters
            .AsNoTracking()
            .Include(chapter => chapter.Subject);

        if (userId.HasValue)
        {
            query = query.Where(chapter => chapter.Subject.CreatedByUserId == userId.Value);
        }

        return query.FirstOrDefaultAsync(
            chapter => chapter.ChapterId == chapterId,
            cancellationToken);
    }

    public async Task<Chapter> GetOrCreateChapterAsync(
        int subjectId,
        int userId,
        string title,
        CancellationToken cancellationToken = default)
    {
        string normalizedTitle = title.Trim();

        Chapter? existingChapter = await _context.Chapters
            .Include(chapter => chapter.Subject)
            .FirstOrDefaultAsync(
                chapter => chapter.SubjectId == subjectId &&
                           chapter.Subject.CreatedByUserId == userId &&
                           chapter.Title == normalizedTitle,
                cancellationToken);

        if (existingChapter is not null)
        {
            return existingChapter;
        }

        int? maxChapterNumber = await _context.Chapters
            .Where(chapter => chapter.SubjectId == subjectId)
            .MaxAsync(chapter => (int?)chapter.ChapterNumber, cancellationToken);

        int chapterNumber = (maxChapterNumber ?? 0) + 1;
        var chapter = new Chapter
        {
            SubjectId = subjectId,
            Title = normalizedTitle,
            ChapterNumber = chapterNumber,
            SortOrder = chapterNumber,
            CreatedAt = DateTime.UtcNow
        };

        await _context.Chapters.AddAsync(chapter, cancellationToken);

        return chapter;
    }

    public async Task AddDocumentAsync(Document document, CancellationToken cancellationToken = default)
    {
        await _context.Documents.AddAsync(document, cancellationToken);
    }

    public Task<Document?> GetDocumentByHashAsync(
        string fileHash,
        int subjectId,
        CancellationToken cancellationToken = default)
    {
        return _context.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.FileHash == fileHash && d.SubjectId == subjectId,
                cancellationToken);
    }

    public void DeleteDocument(Document document)
    {
        _context.Documents.Remove(document);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
