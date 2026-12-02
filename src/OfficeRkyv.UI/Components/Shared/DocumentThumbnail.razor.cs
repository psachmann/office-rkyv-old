using Microsoft.AspNetCore.Components;
using OfficeRkyv.Contracts.Documents;

namespace OfficeRkyv.UI.Components.Shared;

public partial class DocumentThumbnail
{
    /// <summary>The document whose picture this is; a real thumbnail is made from it.</summary>
    [Parameter, EditorRequired]
    public DocumentDto Document { get; set; } = null!;
}
