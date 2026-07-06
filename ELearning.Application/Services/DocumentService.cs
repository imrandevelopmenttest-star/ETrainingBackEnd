using ELearning.Application.DTOs.Document;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public interface IDocumentService
{
    Task<IEnumerable<DocumentDto>> GetAllDocumentsAsync(Guid? organizationId = null); // Full Bank (TrainingId = null)
    Task<IEnumerable<DocumentDto>> GetDocumentsBySectionAsync(Guid sectionId);
    Task<DocumentDto?> GetDocumentByIdAsync(Guid id);
    Task<DocumentDto> UploadDocumentAsync(IFormFile file, CreateDocumentDto dto);
    Task<DocumentDto?> UpdateDocumentAsync(Guid id, UpdateDocumentDto dto);
    Task<bool> DeleteDocumentAsync(Guid id);
    Task<DocumentDto> CopyDocumentToSectionAsync(Guid documentId, Guid sectionId, Guid trainingId);
}

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _context;
    private readonly string _uploadPath;

    public DocumentService(AppDbContext context)
    {
        _context = context;
        _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "documents");

        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
        }
    }

    public async Task<IEnumerable<DocumentDto>> GetAllDocumentsAsync(Guid? organizationId = null)
    {
        // Return all Full Bank documents (TrainingId = null)
        // Organization filter removed - all users can see all documents in full bank
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.TrainingId == null)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DocumentDto
            {
                Id = d.Id,
                Title = d.Title,
                Description = d.Description,
                FileName = d.FileName,
                FilePath = d.FilePath,
                ContentType = d.ContentType,
                FileSize = d.FileSize,
                PageCount = d.PageCount,
                FolderId = d.FolderId,
                OrganizationId = d.OrganizationId,
                TrainingId = d.TrainingId,
                SectionId = d.SectionId,
                SourceDocumentId = d.SourceDocumentId,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<DocumentDto>> GetDocumentsBySectionAsync(Guid sectionId)
    {
        var documents = await _context.Documents
            .Where(d => d.SectionId == sectionId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        return documents.Select(MapToDto);
    }

    public async Task<DocumentDto?> GetDocumentByIdAsync(Guid id)
    {
        var document = await _context.Documents.FindAsync(id);
        return document == null ? null : MapToDto(document);
    }

    public async Task<DocumentDto> UploadDocumentAsync(IFormFile file, CreateDocumentDto dto)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(_uploadPath, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var document = new Document
        {
            Title = string.IsNullOrWhiteSpace(dto.Title) ? Path.GetFileNameWithoutExtension(file.FileName) : dto.Title,
            Description = dto.Description,
            FileName = file.FileName,
            FilePath = $"/uploads/documents/{fileName}",
            ContentType = file.ContentType,
            FileSize = file.Length,
            FolderId = dto.FolderId,
            OrganizationId = dto.OrganizationId
        };

        _context.Documents.Add(document);
        await _context.SaveChangesAsync();

        return MapToDto(document);
    }

    public async Task<DocumentDto?> UpdateDocumentAsync(Guid id, UpdateDocumentDto dto)
    {
        var document = await _context.Documents.FindAsync(id);
        if (document == null) return null;

        if (dto.Title != null) document.Title = dto.Title;
        if (dto.Description != null) document.Description = dto.Description;
        if (dto.FolderId.HasValue) document.FolderId = dto.FolderId;

        document.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapToDto(document);
    }

    public async Task<bool> DeleteDocumentAsync(Guid id)
    {
        var document = await _context.Documents.FindAsync(id);
        if (document == null) return false;

        // If this is a Full Bank document (TrainingId = null), clear SourceDocumentId on all copies first
        if (document.TrainingId == null)
        {
            var copies = await _context.Documents
                .Where(d => d.SourceDocumentId == id)
                .ToListAsync();
            foreach (var copy in copies)
            {
                copy.SourceDocumentId = null;
            }
        }

        // Remove document from all sections first (SectionDocuments junction table)
        var sectionDocuments = await _context.SectionDocuments
            .Where(sd => sd.DocumentId == id)
            .ToListAsync();
        _context.SectionDocuments.RemoveRange(sectionDocuments);

        // Only delete the physical file if this is a source document (not a copy)
        // Copies don't have their own physical files - they share the source's file
        if (document.SourceDocumentId == null)
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", document.FilePath.TrimStart('/'));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        _context.Documents.Remove(document);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<DocumentDto> CopyDocumentToSectionAsync(Guid documentId, Guid sectionId, Guid trainingId)
    {
        // Get the source document
        var sourceDocument = await _context.Documents.FindAsync(documentId);
        if (sourceDocument == null)
            throw new ArgumentException("Source document not found");

        // Check if this document already exists in this section (same source)
        var existingCopy = await _context.Documents
            .AnyAsync(d => d.SourceDocumentId == documentId && d.SectionId == sectionId);

        if (existingCopy)
            throw new InvalidOperationException("Document already exists in this section");

        // Create copy (reference to the same physical file)
        var copy = new Document
        {
            Title = sourceDocument.Title,
            Description = sourceDocument.Description,
            FileName = sourceDocument.FileName,
            FilePath = sourceDocument.FilePath, // Same physical file
            ContentType = sourceDocument.ContentType,
            FileSize = sourceDocument.FileSize,
            PageCount = sourceDocument.PageCount,
            FolderId = null, // Copies don't belong to folders
            OrganizationId = sourceDocument.OrganizationId,
            TrainingId = trainingId,
            SectionId = sectionId,
            SourceDocumentId = documentId
        };

        _context.Documents.Add(copy);
        await _context.SaveChangesAsync();

        return MapToDto(copy);
    }

    private static DocumentDto MapToDto(Document document)
    {
        return new DocumentDto
        {
            Id = document.Id,
            Title = document.Title,
            Description = document.Description,
            FileName = document.FileName,
            FilePath = document.FilePath,
            ContentType = document.ContentType,
            FileSize = document.FileSize,
            PageCount = document.PageCount,
            FolderId = document.FolderId,
            OrganizationId = document.OrganizationId,
            TrainingId = document.TrainingId,
            SectionId = document.SectionId,
            SourceDocumentId = document.SourceDocumentId,
            CreatedAt = document.CreatedAt
        };
    }
}
