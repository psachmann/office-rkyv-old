using System.Globalization;
using Fetchling.Core;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using OfficeRkyv.Contracts.Archives;
using OfficeRkyv.Contracts.Documents;
using OfficeRkyv.UI.Files;
using OfficeRkyv.UI.Shared;
using Radzen;

namespace OfficeRkyv.UI.Components.Shared;

public partial class DocumentList
{
    private IMutation<FileDocumentRequest, DocumentDto> fileDocument = null!;
    private IMutation<UnfileDocumentRequest, DocumentDto> unfileDocument = null!;
    private IMutation<DeleteDocumentRequest, Empty> deleteDocument = null!;

    /// <summary>The documents to list, as the page's query has them.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<DocumentDto> Items { get; set; } = [];

    /// <summary>The user's archives, for the "File into..." part of a tile's menu.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<ArchiveDto> Archives { get; set; } = [];

    /// <summary>The localized heading of the empty state.</summary>
    [Parameter, EditorRequired]
    public string EmptyTitle { get; set; } = "";

    /// <summary>The localized text of the empty state.</summary>
    [Parameter, EditorRequired]
    public string EmptyText { get; set; } = "";

    // The documents in the order the list shows them: newest first (see DocumentOrder).
    private IReadOnlyList<DocumentDto> ordered = [];

    private const string DocumentMenuModule = "./_content/OfficeRkyv.UI/js/document-menu.js";

    // The point of a menu's button, from the script: its left and its bottom edge.
    private sealed record ButtonPoint(double X, double Y);

    protected override void OnParametersSet() => ordered = DocumentOrder.NewestFirst(Items);

    protected override void OnInitialized()
    {
        // The mutations of this list: they start idle and only report executions started from here.
        fileDocument = Track(Documents.CreateFileDocumentMutation(), Failures.Clear);
        unfileDocument = Track(Documents.CreateUnfileDocumentMutation(), Failures.Clear);
        deleteDocument = Track(Documents.CreateDeleteDocumentMutation(), Failures.Clear);
    }

    // The date a tile shows: when the document was added, in the current culture and the host's time zone.
    private static string DateOf(DocumentDto document) =>
        DocumentDate.Format(document.CreatedAt, CultureInfo.CurrentCulture);

    // The id of a tile's "more actions" button, which the menu opens under.
    private static string MoreActionsId(DocumentDto document) => $"more-actions-{document.Id}";

    // A tile's menu (DocumentMenu) opens under its button, whether the button was clicked or activated from the
    // keyboard. The position of a click is not used: Radzen places a menu opened at a click elsewhere than the click.
    private async Task OpenDocumentMenu(MouseEventArgs args, DocumentDto document)
    {
        if (await ButtonPointAsync(MoreActionsId(document)) is { } point)
        {
            args = new MouseEventArgs { ClientX = point.X, ClientY = point.Y };
        }

        ContextMenuService.Open(args, _ => builder =>
            {
                builder.OpenComponent<DocumentMenu>(0);
                builder.AddAttribute(1, nameof(DocumentMenu.Document), document);
                builder.AddAttribute(2, nameof(DocumentMenu.Archives), Archives);
                builder.AddAttribute(
                    3,
                    nameof(DocumentMenu.OnRename),
                    EventCallback.Factory.Create(this, () => OpenRenameDocumentDialog(document))
                );
                builder.AddAttribute(
                    4,
                    nameof(DocumentMenu.OnDelete),
                    EventCallback.Factory.Create(this, () => DeleteDocument(document))
                );
                builder.AddAttribute(
                    5,
                    nameof(DocumentMenu.OnFileInto),
                    EventCallback.Factory.Create<string?>(this, archiveId => FileInto(document, archiveId))
                );
                builder.CloseComponent();
            });
    }

    // The left and bottom edge of an element, or null when the page no longer has it.
    private async Task<ButtonPoint?> ButtonPointAsync(string elementId)
    {
        try
        {
            await using var script = await JS.InvokeAsync<IJSObjectReference>("import", DocumentMenuModule);
            return await script.InvokeAsync<ButtonPoint?>("anchorOf", elementId);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            return null;
        }
    }

    // Files the document into an archive, or returns it to the inbox when no archive is given.
    private void FileInto(DocumentDto document, string? archiveId)
    {
        Failures.Clear();

        if (archiveId is null)
        {
            unfileDocument.Execute(new UnfileDocumentRequest { DocumentId = document.Id, Version = document.Version });
        }
        else
        {
            fileDocument.Execute(
                new FileDocumentRequest
                {
                    DocumentId = document.Id,
                    Version = document.Version,
                    ArchiveId = archiveId,
                }
            );
        }
    }

    // The refusal (unknown or deleted document) is thrown by opening the stream, so it is shown like every other
    // refusal on this page and nothing has been handed to the host yet.
    private async Task DownloadDocument(DocumentDto document)
    {
        Failures.Clear();

        try
        {
            await using var content = await Documents.OpenDownloadAsync(document);
            var saved = await FileSaver.SaveAsync(document.FileName, document.ContentType, content);

            // The host says where the file went when it can: the desktop does, a browser has its own list.
            if (saved.Location is { } location)
            {
                NotificationService.Notify(
                    new NotificationMessage
                    {
                        Severity = NotificationSeverity.Success,
                        Summary = Localizer["SavedTo", location],
                    }
                );
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Failures.Show(exception);
        }
    }

    private async Task OpenRenameDocumentDialog(DocumentDto document) =>
        await DialogService.OpenAsync<DocumentDialog>(
            Localizer["RenameDocument"],
            new Dictionary<string, object?> { [nameof(DocumentDialog.Document)] = document },
            new DialogOptions { Width = "28rem" }
        );

    private async Task DeleteDocument(DocumentDto document)
    {
        var confirmed = await DialogService.Confirm(
            Localizer["DeleteDocumentConfirm", document.Title],
            Localizer["DeleteDocumentTitle"],
            new ConfirmOptions
            {
                OkButtonText = Localizer["ConfirmDelete"],
                CancelButtonText = Localizer["ConfirmCancel"],
            }
        );

        if (confirmed == true)
        {
            Failures.Clear();
            deleteDocument.Execute(new DeleteDocumentRequest { DocumentId = document.Id, Version = document.Version });
        }
    }
}
