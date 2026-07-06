using ELearning.Application.DTOs.Video;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public interface IVideoService
{
    Task<IEnumerable<VideoDto>> GetAllVideosAsync(Guid? organizationId = null); // Full Bank (TrainingId = null)
    Task<IEnumerable<VideoDto>> GetVideosBySectionAsync(Guid sectionId);
    Task<VideoDto?> GetVideoByIdAsync(Guid id);
    Task<VideoDto> UploadVideoAsync(IFormFile file, CreateVideoDto dto);
    Task<VideoDto?> UpdateVideoAsync(Guid id, UpdateVideoDto dto);
    Task<bool> DeleteVideoAsync(Guid id);
    Task<VideoDto> CopyVideoToSectionAsync(Guid videoId, Guid sectionId, Guid trainingId);
}

public class VideoService : IVideoService
{
    private readonly AppDbContext _context;
    private readonly string _uploadPath;

    public VideoService(AppDbContext context)
    {
        _context = context;
        _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "videos");

        if (!Directory.Exists(_uploadPath))
        {
            Directory.CreateDirectory(_uploadPath);
        }
    }

    public async Task<IEnumerable<VideoDto>> GetAllVideosAsync(Guid? organizationId = null)
    {
        // Return all Full Bank videos (TrainingId = null)
        // Organization filter removed - all users can see all videos in full bank
        var videos = await _context.Videos
            .AsNoTracking()
            .Where(v => v.TrainingId == null)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

        return videos.Select(MapToDto);
    }

    public async Task<IEnumerable<VideoDto>> GetVideosBySectionAsync(Guid sectionId)
    {
        var videos = await _context.Videos
            .Where(v => v.SectionId == sectionId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

        return videos.Select(MapToDto);
    }

    public async Task<VideoDto?> GetVideoByIdAsync(Guid id)
    {
        var video = await _context.Videos.FindAsync(id);
        return video == null ? null : MapToDto(video);
    }

    public async Task<VideoDto> UploadVideoAsync(IFormFile file, CreateVideoDto dto)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(_uploadPath, fileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var video = new Video
        {
            Title = string.IsNullOrWhiteSpace(dto.Title) ? Path.GetFileNameWithoutExtension(file.FileName) : dto.Title,
            Description = dto.Description,
            FileName = file.FileName,
            FilePath = $"/uploads/videos/{fileName}",
            ContentType = file.ContentType,
            FileSize = file.Length,
            FolderId = dto.FolderId,
            OrganizationId = dto.OrganizationId
        };

        _context.Videos.Add(video);
        await _context.SaveChangesAsync();

        return MapToDto(video);
    }

    public async Task<VideoDto?> UpdateVideoAsync(Guid id, UpdateVideoDto dto)
    {
        var video = await _context.Videos.FindAsync(id);
        if (video == null) return null;

        if (dto.Title != null) video.Title = dto.Title;
        if (dto.Description != null) video.Description = dto.Description;
        if (dto.FolderId.HasValue) video.FolderId = dto.FolderId;

        video.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapToDto(video);
    }

    public async Task<bool> DeleteVideoAsync(Guid id)
    {
        var video = await _context.Videos.FindAsync(id);
        if (video == null) return false;

        // If this is a Full Bank video (TrainingId = null), clear SourceVideoId on all copies first
        if (video.TrainingId == null)
        {
            var copies = await _context.Videos
                .Where(v => v.SourceVideoId == id)
                .ToListAsync();
            foreach (var copy in copies)
            {
                copy.SourceVideoId = null;
            }
        }

        // Remove video from all sections first (SectionVideos junction table)
        var sectionVideos = await _context.SectionVideos
            .Where(sv => sv.VideoId == id)
            .ToListAsync();
        _context.SectionVideos.RemoveRange(sectionVideos);

        // Only delete the physical file if this is a source video (not a copy)
        // Copies don't have their own physical files - they share the source's file
        if (video.SourceVideoId == null)
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", video.FilePath.TrimStart('/'));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        _context.Videos.Remove(video);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<VideoDto> CopyVideoToSectionAsync(Guid videoId, Guid sectionId, Guid trainingId)
    {
        // Get the source video
        var sourceVideo = await _context.Videos.FindAsync(videoId);
        if (sourceVideo == null)
            throw new ArgumentException("Source video not found");

        // Check if this video already exists in this section (same source)
        var existingCopy = await _context.Videos
            .AnyAsync(v => v.SourceVideoId == videoId && v.SectionId == sectionId);

        if (existingCopy)
            throw new InvalidOperationException("Video already exists in this section");

        // Create copy (reference to the same physical file)
        var copy = new Video
        {
            Title = sourceVideo.Title,
            Description = sourceVideo.Description,
            FileName = sourceVideo.FileName,
            FilePath = sourceVideo.FilePath, // Same physical file
            ContentType = sourceVideo.ContentType,
            FileSize = sourceVideo.FileSize,
            DurationSeconds = sourceVideo.DurationSeconds,
            ThumbnailPath = sourceVideo.ThumbnailPath,
            FolderId = null, // Copies don't belong to folders
            OrganizationId = sourceVideo.OrganizationId,
            TrainingId = trainingId,
            SectionId = sectionId,
            SourceVideoId = videoId
        };

        _context.Videos.Add(copy);
        await _context.SaveChangesAsync();

        return MapToDto(copy);
    }

    private static VideoDto MapToDto(Video video)
    {
        return new VideoDto
        {
            Id = video.Id,
            Title = video.Title,
            Description = video.Description,
            FileName = video.FileName,
            FilePath = video.FilePath,
            ContentType = video.ContentType,
            FileSize = video.FileSize,
            DurationSeconds = video.DurationSeconds,
            ThumbnailPath = video.ThumbnailPath,
            FolderId = video.FolderId,
            OrganizationId = video.OrganizationId,
            TrainingId = video.TrainingId,
            SectionId = video.SectionId,
            SourceVideoId = video.SourceVideoId,
            CreatedAt = video.CreatedAt
        };
    }
}
