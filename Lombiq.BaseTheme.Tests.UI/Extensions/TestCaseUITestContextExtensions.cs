using Atata;
using Lombiq.HelpfulLibraries.OrchardCore.Mvc;
using Lombiq.Tests.UI.Extensions;
using Lombiq.Tests.UI.Services;
using OpenQA.Selenium;
using Shouldly;
using System;
using System.Threading.Tasks;
using BaseThemeCoreAdminController = Lombiq.BaseTheme.Core.Controllers.AdminController;

namespace Lombiq.BaseTheme.Tests.UI.Extensions;

public static class TestCaseUITestContextExtensions
{
    public static async Task TestBaseThemeFeaturesAsync(this UITestContext context, bool skipLogin = false)
    {
        await context.ExecuteRecipeDirectlyAsync("Lombiq.BaseTheme.Native.Samples");
        await context.GoToHomePageAsync();

        var classes = context.Get(By.Id("footer")).GetAttribute("class") ?? string.Empty;
        classes.Split().ShouldContain("text-center");
        context.TestZoneInsertion();
        await context.TestMainMenuWithAuthenticationAsync(skipLogin);
    }

    public static void TestZoneInsertion(this UITestContext context)
    {
        context.Get(By.ClassName("zoneInsertionExample_header"))
            .Text
            .Trim()
            .ShouldBe("Here you can easily inject shapes into the zones, kind of like always enabled widgets.");

        context.GetAllWhenOneExists(By.ClassName("zoneInsertionExample_footer"))
            .Count
            .ShouldBe(2);
    }

    public static async Task TestMainMenuWithAuthenticationAsync(this UITestContext context, bool skipLogin = false)
    {
        await context.ClickMainMenuPathAsync("Account", "Admin");
        context.SwitchToLastWindow();
        await context.DoWithRetriesOrFailAsync(() =>
            Task.FromResult(new Uri(context.Driver.Url).AbsolutePath == "/Admin"));
        context.SwitchToFirstWindow();

        await context.ClickMainMenuPathAsync("Account", "Log Out");

        if (skipLogin) return;

        await context.ClickMainMenuPathAsync("Log In");
        context.Exists(By.XPath("//form[@action = '/Login']/../*[starts-with(name(), 'h') and contains(., 'Log in')]"));
    }

    public static async Task TestBaseThemeDependencyIsEnabledAsync(this UITestContext context)
    {
        await context.GoToFeaturesAsync();
        context.Exists(By.Id("btn-disable-Lombiq_HelpfulExtensions_Widgets"));
    }

    public static void TestBlogRecipeMenuItemsAddedToMainMenu(this UITestContext context)
    {
        context.Get(By.CssSelector(".menuWidget__content .nav-link[href='/']")).Text.Trim().ShouldBe("Home");
        context.Get(By.CssSelector(".menuWidget__content .nav-link[href='/about']")).Text.Trim().ShouldBe("About");
    }

    public static async Task TestAddingMenuItemToBlogMainMenuAsync(this UITestContext context)
    {
        // The menu item has to be added through the admin by editing the menu like this because it can't be added
        // through a recipe. The setup recipe in OSOCE executes the Blog recipe which already creates a menu with the
        // "main-menu" alias. As it uses a random UUID for Content Item ID, it can't be updated from another recipe (if
        // attempted the setup will throw "ValidationException: Your alias is already in use." exception).
        // See https://github.com/OrchardCMS/OrchardCore/issues/16070 for a possible solution.
        await context.GoToAdminRelativeUrlAsync("/Contents/ContentItems/Menu");
        await context.ClickReliablyOnAsync(By.ClassName("edit"));

        await context.ClickReliablyOnAsync(By.XPath("//button[contains(., 'Add Menu Item')]"));
        await context.ClickReliablyOnAsync(By.XPath(
            "//div[contains(@class, 'card') and .//h4[contains(., 'Content Menu Item')]]//div[contains(@class, 'card-footer')]//a"));
        await context.ClickAndFillInWithRetriesAsync(By.Id("ContentMenuItemPart_Name"), "My Content");

        await context.SetContentPickerByDisplayTextAsync(
            "ContentMenuItemPart",
            "SelectedContentItem",
            "Man must explore, and this is exploration at its greatest");

        await context.ClickPublishUntilNavigationHasOccurredAsync();
        await context.ClickPublishAsync();
        context.ShouldHaveNoValidationErrors();

        await context.GoToHomePageAsync();
        context
            .Get(By.XPath("id('navigation')//li[contains(@class, 'menuWidget__topLevel')]/a[@href='/blog/post-1']"))
            .Text
            .Trim()
            .ShouldBe("My Content");
    }

    public static async Task TestBaseThemeSiteSettingsAsync(
        this UITestContext context,
        Func<Task> selectFromMediaLibraryAsync = null,
        By byIcon = null)
    {
        await context.GoToAsync<BaseThemeCoreAdminController>(controller => controller.Index());
        await context.SetCheckboxValueAsync(By.Id("HideMenu"));

        if (context.Exists(By.XPath("//div[contains(@class, 'thumb-container')]").Safely()))
        {
            await context.ClickReliablyOnAsync(By.XPath("//div[contains(@class, 'thumb-container')]"));
            await context.ClickReliablyOnAsync(By.CssSelector("#Editor .delete-button").OfAnyVisibility());
        }

        selectFromMediaLibraryAsync ??= async () =>
        {
            await context.ClickReliablyOnAsync(By.XPath("//div[contains(@class, 'folder-name') and contains(., 'Icons')]"));
            await context.ClickReliablyOnAsync(By.XPath(
                "//tr[contains(@class, 'media-item') and .//div[contains(@class, 'media-name-cell') and contains(., ' oc-favicon.ico ')]]"));
            await context.ClickReliablyOnAsync(By.ClassName("mediaFieldSelectButton"));
        };
        byIcon ??= By.CssSelector("head link[href*='/media/Icons/oc-favicon.ico'][rel='shortcut icon'][type='image/x-icon']");

        // We are saving the settings, so we leave some time for the editor button to appear, without using
        // Task.Delay().
        await context.ClickReliablyOnSubmitAsync();
        await context.ClickReliablyOnAsync(By.CssSelector("#Editor .btn-group .btn-secondary:not([disabled]):not(.disabled)"));
        await selectFromMediaLibraryAsync();

        await context.ClickReliablyOnAsync(By.ClassName("save"));
        context.ShouldBeSuccess("Site settings updated successfully.");

        await context.GoToHomePageAsync();
        context.Exists(byIcon.OfAnyVisibility());
        context.Missing(By.CssSelector("#navigation .menuWidget__content"));
    }
}
