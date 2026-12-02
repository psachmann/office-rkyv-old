using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace OfficeRkyv.FunctionalTests;

/// <summary>
/// A page that lists documents, as a person uses it on the inbox and on an archive page: the documents, and the
/// actions on each. The inbox and the archive page build on it.
/// </summary>
public class DocumentListPage(IPage page)
{
    /// <summary>The name of what the page shows: the inbox, or the archive's name.</summary>
    public ILocator Heading => page.GetByTestId("page-heading");

    /// <summary>The alert a refusal is shown in, the one place on the page.</summary>
    public ILocator Error => page.GetByTestId("page-error");

    public ILocator EmptyState => page.GetByTestId("empty-state");

    public ILocator Dialog => page.GetByRole(AriaRole.Dialog);

    /// <summary>Radzen shows a confirmation as an alert dialog, unlike the create and rename forms.</summary>
    public ILocator ConfirmationDialog => page.GetByRole(AriaRole.Alertdialog);

    /// <summary>
    /// The tile of the document with exactly this title. The file name is shown on the tile too, and it keeps the
    /// name the file was uploaded with when the title is renamed, so only the title decides which tile it is.
    /// </summary>
    public ILocator DocumentTile(string title) =>
        page.GetByTestId("document-tile")
            .Filter(new() { Has = page.GetByTestId("document-title").GetByText(title, new() { Exact = true }) });

    /// <summary>The "more actions" button of a document's tile; its menu holds rename, file into and delete.</summary>
    private ILocator MoreActionsButton(string title) =>
        DocumentTile(title).GetByRole(AriaRole.Button, new() { Name = $"More actions for {title}", Exact = true });

    /// <summary>An entry of the open tile menu: its actions, or the archives that "File into..." shows in their place.</summary>
    private ILocator MenuEntry(string name) =>
        page.GetByTestId("document-menu").GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true });

    /// <summary>Chooses a document's download action and returns the download the browser received.</summary>
    public Task<IDownload> DownloadAsync(string title) =>
        page.RunAndWaitForDownloadAsync(async () =>
            await DocumentTile(title).GetByRole(AriaRole.Button, new() { Name = "Download" }).ClickAsync()
        );

    /// <summary>Opens a document's menu, chooses "File into..." and then the target in the archive list.</summary>
    public async Task FileDocumentIntoAsync(string title, string target)
    {
        await MoreActionsButton(title).ClickAsync();
        await MenuEntry("File into...").ClickAsync();
        await MenuEntry(target).ClickAsync();
    }

    /// <summary>Opens a document's rename dialog from its menu.</summary>
    public async Task OpenRenameDialogAsync(string title)
    {
        await MoreActionsButton(title).ClickAsync();
        await MenuEntry("Rename").ClickAsync();
    }

    public async Task RenameDocumentAsync(string title, string newTitle)
    {
        await OpenRenameDialogAsync(title);
        await Dialog.GetByLabel("Title").FillAsync(newTitle);
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Rename document", Exact = true }).ClickAsync();
        await Expect(Dialog).ToBeHiddenAsync();
    }

    public async Task DeleteDocumentAsync(string title)
    {
        await MoreActionsButton(title).ClickAsync();
        await MenuEntry("Delete").ClickAsync();
        await ConfirmDeleteAsync();
    }

    protected async Task ConfirmDeleteAsync()
    {
        await ConfirmationDialog.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
        await Expect(ConfirmationDialog).ToBeHiddenAsync();
    }
}
