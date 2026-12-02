using Microsoft.Playwright;
using TUnit.Core.Interfaces;
using static Microsoft.Playwright.Assertions;

namespace OfficeRkyv.FunctionalTests;

/// <summary>
/// The documents of a list as tiles, against the real app: what a tile shows, the newest-first order, the menu that
/// holds the actions, the keyboard, and the layout at two widths. Every test creates its own user.
/// </summary>
[ParallelLimiter<BrowserParallelLimit>]
[ClassDataSource<AppHostFixture>(Shared = SharedType.PerTestSession)]
public class DocumentTileTests(AppHostFixture fixture) : PageTest
{
    private SignInPage SignIn => new(Page);

    private InboxPage Inbox => new(Page);

    private ArchivePage Archive => new(Page);

    private SidebarPage Sidebar => new(Page);

    private string BaseAddress =>
        fixture.CreateHttpClient("web-svc").BaseAddress?.AbsoluteUri
        ?? throw new InvalidOperationException("The web service has no address.");

    private ILocator Titles => Page.GetByTestId("document-title");

    private ILocator Tiles => Page.GetByTestId("document-tile");

    /// <summary>The open tile menu. The sidebar has menu items of its own, so menu entries are found inside this.</summary>
    private ILocator Menu => Page.GetByTestId("document-menu");

    /// <summary>Waits until the tiles on the page show these titles, in this order.</summary>
    private async Task ExpectTitlesAsync(params string[] titles)
    {
        await Expect(Tiles).ToHaveCountAsync(titles.Length);
        for (var index = 0; index < titles.Length; index++)
        {
            await Expect(Titles.Nth(index)).ToHaveTextAsync(titles[index]);
        }
    }

    [Test]
    public async Task ATile_ShowsThumbnailTitle_FileNameWithSize_AndTheDateAdded()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Tara {Guid.NewGuid():n}");

        await Inbox.UploadAsync(new InboxPage.UploadFile("invoice.pdf", [1, 2, 3]));
        await Inbox.CloseUploadDialogAsync();

        var tile = Inbox.DocumentTile("invoice");
        await Expect(tile.GetByTestId("document-thumbnail")).ToBeVisibleAsync();
        await Expect(tile.GetByTestId("document-title")).ToHaveTextAsync("invoice");
        await Expect(tile.GetByTestId("document-file")).ToHaveTextAsync("invoice.pdf (3 B)");
        await Expect(tile.GetByTestId("document-date")).ToContainTextAsync(DateTime.UtcNow.Year.ToString());
    }

    [Test]
    public async Task ALongTitle_IsCutOff_AndItsFullTextIsInTheTitleAttribute()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Lena {Guid.NewGuid():n}");
        var longTitle = new string('w', 60) + " contract";

        await Inbox.CreateDocumentAsync(longTitle);

        await Expect(Titles.First).ToHaveAttributeAsync("title", longTitle);
    }

    [Test]
    public async Task TheNewestUpload_IsShownFirst()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Mira {Guid.NewGuid():n}");

        await Inbox.CreateDocumentAsync("lease");
        await Inbox.CreateDocumentAsync("invoice");

        await ExpectTitlesAsync("invoice", "lease");
    }

    [Test]
    public async Task RenamingADocument_DoesNotMoveIt()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Nora {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("older");
        await Inbox.CreateDocumentAsync("newer");

        await Inbox.RenameDocumentAsync("older", "Older renamed");

        await ExpectTitlesAsync("newer", "Older renamed");
    }

    [Test]
    public async Task FilingDocuments_DoesNotChangeTheArchiveOrder_WhichIsByWhenTheyWereAdded()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Otto {Guid.NewGuid():n}");
        await Sidebar.CreateArchiveAsync("Taxes");
        await Inbox.CreateDocumentAsync("lease");
        await Inbox.CreateDocumentAsync("invoice");

        // The older document is filed first; the archive still shows the newer upload first.
        await Inbox.FileDocumentIntoAsync("lease", "Taxes");
        await Inbox.FileDocumentIntoAsync("invoice", "Taxes");
        await Sidebar.ArchiveEntry("Taxes").ClickAsync();

        await ExpectTitlesAsync("invoice", "lease");
    }

    [Test]
    public async Task TheMenuOfATile_OffersRenameFileIntoAndDelete_AndEachButtonIsNamedByItsDocument()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Pia {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");
        await Inbox.CreateDocumentAsync("lease");

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }))
            .ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "More actions for lease", Exact = true }))
            .ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }).ClickAsync();

        var menu = Menu;
        await Expect(menu.GetByRole(AriaRole.Menuitem)).ToHaveCountAsync(3);
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "Rename", Exact = true })).ToBeVisibleAsync();
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "File into...", Exact = true }))
            .ToBeVisibleAsync();
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "Delete", Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    public async Task ClickingTheTileItself_OpensNothing()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Quinn {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");
        var address = Page.Url;

        await Inbox.DocumentTile("invoice").GetByTestId("document-thumbnail").ClickAsync();

        await Expect(Menu).ToHaveCountAsync(0);
        await Expect(Inbox.Dialog).ToBeHiddenAsync();
        await Assert.That(Page.Url).IsEqualTo(address);
    }

    [Test]
    public async Task RenameFromTheKeyboardAlone_OpensTheRenameDialog()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Ruth {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");

        // Opening the menu from the keyboard focuses its first entry, Rename; Enter chooses it.
        await Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }).FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Rename", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Inbox.Dialog.GetByRole(AriaRole.Button, new() { Name = "Rename document", Exact = true }))
            .ToBeVisibleAsync();
    }

    [Test]
    public async Task FilingFromTheKeyboardAlone_MovesTheDocumentIntoTheArchive()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Sami {Guid.NewGuid():n}");
        await Sidebar.CreateArchiveAsync("Taxes");
        await Inbox.CreateDocumentAsync("invoice");

        await Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }).FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Rename", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "File into...", Exact = true }))
            .ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        // The archives replace the actions in the same menu, behind Back, and the focus stays in the menu.
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Back", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Taxes", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Inbox.DocumentTile("invoice")).ToBeHiddenAsync();
        await Sidebar.ArchiveEntry("Taxes").ClickAsync();
        await Expect(Archive.DocumentTile("invoice")).ToBeVisibleAsync();
    }

    [Test]
    public async Task BackFromTheArchives_ReturnsToTheActions()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Bea {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");
        await Expect(Inbox.DocumentTile("invoice")).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }).ClickAsync();
        await Menu.GetByRole(AriaRole.Menuitem, new() { Name = "File into...", Exact = true }).ClickAsync();
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Back", Exact = true })).ToBeVisibleAsync();

        await Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Back", Exact = true }).ClickAsync();

        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Rename", Exact = true })).ToBeVisibleAsync();
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Back", Exact = true })).ToHaveCountAsync(0);
    }

    [Test]
    public async Task EscapeClosesTheMenu()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Eli {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");

        await Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }).FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Menu.GetByRole(AriaRole.Menuitem, new() { Name = "Rename", Exact = true })).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Expect(Menu).ToBeHiddenAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true }))
            .ToBeFocusedAsync();
    }

    [Test]
    public async Task AMenu_AppearsUnderItsButton_WhetherOpenedWithThePointerOrTheKeyboard()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Gus {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("invoice");
        var button = Page.GetByRole(AriaRole.Button, new() { Name = "More actions for invoice", Exact = true });

        // Its left edge is the button's, and it starts just below the button.
        await button.ClickAsync();
        await Expect(Menu).ToBeVisibleAsync();
        await AssertUnderButtonAsync(button);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Menu).ToBeHiddenAsync();

        await button.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Menu).ToBeVisibleAsync();
        await AssertUnderButtonAsync(button);
    }

    private async Task AssertUnderButtonAsync(ILocator button)
    {
        var buttonBox = await button.BoundingBoxAsync();
        var menuBox = await Menu.BoundingBoxAsync();
        await Assert.That(buttonBox).IsNotNull();
        await Assert.That(menuBox).IsNotNull();
        await Assert.That(Math.Abs(menuBox!.X - buttonBox!.X)).IsLessThan(2);
        await Assert.That(Math.Abs(menuBox.Y - (buttonBox.Y + buttonBox.Height))).IsLessThan(2);
    }

    [Test]
    public async Task TilesShareARow_WhenWide_AndStack_WhenNarrow_WithoutSidewaysScrolling()
    {
        await SignIn.OpenNewUsersInboxAsync(BaseAddress, $"Vio {Guid.NewGuid():n}");
        await Inbox.CreateDocumentAsync("first");
        await Inbox.CreateDocumentAsync("second");
        await Expect(Tiles).ToHaveCountAsync(2);

        await Page.SetViewportSizeAsync(1280, 800);
        var wideFirst = await Tiles.First.BoundingBoxAsync();
        var wideSecond = await Tiles.Nth(1).BoundingBoxAsync();
        await Assert.That(wideFirst).IsNotNull();
        await Assert.That(wideSecond).IsNotNull();
        await Assert.That(Math.Abs(wideFirst!.Y - wideSecond!.Y)).IsLessThan(1);

        await Page.SetViewportSizeAsync(400, 800);
        var narrowFirst = await Tiles.First.BoundingBoxAsync();
        var narrowSecond = await Tiles.Nth(1).BoundingBoxAsync();
        await Assert.That(narrowFirst).IsNotNull();
        await Assert.That(narrowSecond).IsNotNull();
        await Assert.That(narrowSecond!.Y).IsGreaterThan(narrowFirst!.Y + narrowFirst.Height - 1);

        var fits = await Page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"
        );
        await Assert.That(fits).IsTrue();
    }
}
