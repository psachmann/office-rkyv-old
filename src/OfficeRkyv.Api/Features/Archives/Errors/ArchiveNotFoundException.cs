namespace OfficeRkyv.Api.Features.Archives.Errors;

/// <summary>An archive named by a write or a query does not exist, or belongs to another user. Reaches clients as <c>NOT_FOUND</c>.</summary>
public sealed class ArchiveNotFoundException(Guid archiveId) : Exception($"Archive '{archiveId}' does not exist.");
