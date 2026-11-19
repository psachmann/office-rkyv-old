namespace OfficeRkyv.Api.Features.Documents.Errors;

/// <summary>A document named by a write or a query does not exist, or belongs to another user. Reaches clients as <c>NOT_FOUND</c>.</summary>
public sealed class DocumentNotFoundException(Guid documentId) : Exception($"Document '{documentId}' does not exist.");
