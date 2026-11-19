namespace OfficeRkyv.Api.Features.Archives.Errors;

/// <summary>An operation the archive's deleted state refuses, such as renaming it or filing a document into it. Reaches clients as <c>archive_deleted</c>.</summary>
public sealed class ArchiveDeletedException(Guid archiveId) : Exception($"Archive '{archiveId}' is deleted.");
