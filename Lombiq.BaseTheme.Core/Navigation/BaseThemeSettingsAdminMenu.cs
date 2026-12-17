using Lombiq.BaseTheme.Core.Controllers;
using Lombiq.BaseTheme.Core.Permissions;
using Lombiq.HelpfulLibraries.OrchardCore.Navigation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace Lombiq.BaseTheme.Core.Navigation;

public class BaseThemeSettingsAdminMenu : AdminMenuNavigationProviderBase
{
    public BaseThemeSettingsAdminMenu(
        IHttpContextAccessor hca,
        IStringLocalizer<BaseThemeSettingsAdminMenu> stringLocalizer)
        : base(hca, stringLocalizer)
    {
    }

    protected override void Build(NavigationBuilder builder)
    {
        if (_hca.HttpContext is not { } context) return;

        builder.Add(T["Settings"], settings => settings
            .Add(T["Base Theme"], T["Base Theme"], baseTheme => baseTheme
                .ActionTask<AdminController>(context, controller => controller.Index())
                .Permission(BaseThemeSettingsPermissions.ManageBaseThemeSettings)
                .LocalNav()
            ));
    }
}
