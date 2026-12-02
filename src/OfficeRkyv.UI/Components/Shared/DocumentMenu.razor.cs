using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using OfficeRkyv.Contracts.Archives;
using OfficeRkyv.Contracts.Documents;
using Radzen;

namespace OfficeRkyv.UI.Components.Shared;

public partial class DocumentMenu : IAsyncDisposable
{
    // Where a document can be filed: an archive, or the inbox (no archive id).
    private sealed record FileTarget(string? ArchiveId, string Text);

    private ElementReference menu;
    private IJSObjectReference? script;
    private bool choosingArchive;

    // The first render, and every change of part, focuses the first entry.
    private bool focusPending = true;
    private IReadOnlyList<FileTarget> targets = [];

    /// <summary>The document the menu acts on.</summary>
    [Parameter, EditorRequired]
    public DocumentDto Document { get; set; } = null!;

    /// <summary>The user's archives, for "File into...".</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<ArchiveDto> Archives { get; set; } = [];

    /// <summary>Raised when "Rename" is chosen; the menu is closed by then.</summary>
    [Parameter, EditorRequired]
    public EventCallback OnRename { get; set; }

    /// <summary>Raised when "Delete" is chosen; the menu is closed by then.</summary>
    [Parameter, EditorRequired]
    public EventCallback OnDelete { get; set; }

    /// <summary>Raised with the archive chosen under "File into...", or null for the inbox.</summary>
    [Parameter, EditorRequired]
    public EventCallback<string?> OnFileInto { get; set; }

    protected override void OnParametersSet()
    {
        var list = new List<FileTarget>();

        // The inbox comes first, and only when the document is filed; then the other archives.
        if (Document.HasArchiveId)
        {
            list.Add(new FileTarget(null, Localizer["FileIntoInbox"]));
        }

        list.AddRange(
            Archives
                .Where(archive => !Document.HasArchiveId || archive.Id != Document.ArchiveId)
                .Select(archive => new FileTarget(archive.Id, archive.Name))
        );

        targets = list;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            script ??= await JS.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/OfficeRkyv.UI/js/document-menu.js"
            );

            if (firstRender)
            {
                await script.InvokeVoidAsync("listenForArrowKeys", menu);
            }

            if (focusPending)
            {
                focusPending = false;
                await script.InvokeVoidAsync("focusFirst", menu);
            }
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // The menu was closed before the page got to it: its elements are gone, and an exception here would take
            // the whole circuit down.
        }
    }

    // Escape closes the menu, and Radzen gives the focus back to the button that opened it.
    private void OnKeyDown(KeyboardEventArgs args)
    {
        if (args.Key is "Escape" or "Esc")
        {
            ContextMenuService.Close();
        }
    }

    private void ShowArchives()
    {
        choosingArchive = true;
        focusPending = true;
    }

    private void ShowActions()
    {
        choosingArchive = false;
        focusPending = true;
    }

    private async Task RenameAsync()
    {
        ContextMenuService.Close();
        await OnRename.InvokeAsync();
    }

    private async Task DeleteAsync()
    {
        ContextMenuService.Close();
        await OnDelete.InvokeAsync();
    }

    private async Task FileIntoAsync(string? archiveId)
    {
        ContextMenuService.Close();
        await OnFileInto.InvokeAsync(archiveId);
    }

    public async ValueTask DisposeAsync()
    {
        if (script is not null)
        {
            try
            {
                await script.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone, and the page with it.
            }
        }
    }
}
