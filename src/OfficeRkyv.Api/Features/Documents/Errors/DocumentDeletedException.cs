namespace OfficeRkyv.Api.Features.Documents.Errors;

/// <summary>An operation the document's deleted state refuses, such as renaming, filing or unfiling it. Reaches clients as <c>document_deleted</c>.</summary>
public sealed class DocumentDeletedException(Guid documentId) : Exception($"Document '{documentId}' is deleted.");
