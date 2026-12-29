![YAFLogo](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/images/Logos/YAFLogo.svg)


[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20Me-ff5e5b?logo=ko-fi&logoColor=white)](https://ko-fi.com/w8tcha)

[YAF.NET](https://yetanotherforum.net) Razor Pages Client Library  

## Prerequisites:
* ASP.NET Core 10.0 (YAF v4.x)

# Quick Guide

## Add the YAF Nuget Packages
1. Install the [YAFNET.RazorPages](https://www.nuget.org/packages/YAFNET.RazorPages/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/YAFNET.RazorPages.svg)](https://nuget.org/packages/YAFNET.RazorPages)

``` cmd
> dotnet add package YAFNET.RazorPages
```

2. Depending on which Data Provider you want top use add the package ..

[**YAFNET.Data.SqlServer**](https://www.nuget.org/packages/YAFNET.Data.SqlServer/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/YAFNET.Data.SqlServer.svg)](https://nuget.org/packages/YAFNET.Data.SqlServer)

``` cmd
> dotnet add package YAFNET.Data.SqlServer
```

[**YAF.Data.MySQL**](https://www.nuget.org/packages/YAFNET.Data.MySQL/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/YAFNET.Data.MySQL.svg)](https://nuget.org/packages/YAFNET.Data.MySQL)

``` cmd
> dotnet add package YAFNET.Data.MySQL
```

[**YAFNET.Data.PostgreSQL**](https://www.nuget.org/packages/YAFNET.Data.PostgreSQL/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/YAFNET.Data.PostgreSQL.svg)](https://nuget.org/packages/YAFNET.Data.PostgreSQL)

``` cmd
> dotnet add package YAFNET.Data.PostgreSQL
```

[**YAFNET.Data.Sqlite**](https://www.nuget.org/packages/YAFNET.Data.Sqlite/) Package via Nuget Browser or the console

[![NuGet](https://img.shields.io/nuget/v/YAFNET.Data.Sqlite.svg)](https://nuget.org/packages/YAFNET.Data.Sqlite)

``` cmd
> dotnet add package YAFNET.Data.Sqlite
```

[**YAFNET.Data.Sqlite.Data**](https://www.nuget.org/packages/YAFNET.Data.Sqlite.Data/) Package via Nuget Browser or the console, SQLite with Microsoft.Data.Sqlite instead of System.Data.SQLite (also runs on ARM64, set `"ConnectionProviderName": "Microsoft.Data.Sqlite"`)

[![NuGet](https://img.shields.io/nuget/v/YAFNET.Data.Sqlite.Data.svg)](https://nuget.org/packages/YAFNET.Data.Sqlite.Data)

``` cmd
> dotnet add package YAFNET.Data.Sqlite.Data
```

## Getting Started

### Program.cs
In the `Program.cs` add the following.

``` csharp
 var builder = WebApplication.CreateBuilder(args);

builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

builder.Host.ConfigureYafLogging();

builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
{
    containerBuilder.RegisterYafModules();
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddAreaPageRoute("Forums", "/SiteMap", "/Sitemap.xml");
}).AddYafRazorPages(builder.Environment);

builder.Services.AddYafCore(builder.Configuration, "/Forums");

// only needed for blazor
builder.Services.AddServerSideBlazor();

var app = builder.Build();

....

app.RegisterAutofac();

app.UseYafCore(BoardContext.Current.ServiceLocator);

app.UseRobotsTxt(app.Environment);

app.MapRazorPages();

app.MapAreaControllerRoute(
    name: "default",
    areaName: "Forums",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllers();

app.MapYafHubs();

await app.RunAsync();
```

Now the Forum is ready and you can add a link to your `_Layout.cshtml`

``` csharp
 <li class="nav-item">
     <a class="nav-link" asp-area="Forums" asp-page="/Index">Forums</a>
 </li>
```


### Show the forum in the layout of your site
Without further steps the forum pages have their own layout. To show them with the header and footer of your site, add the file `Areas/Forums/Pages/Shared/_SiteLayout.cshtml` (since 4.2.4):

``` html
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper YAF.Web.TagHelpers.*, YAF.Web

<!DOCTYPE html>
<html>
<head>
    @await RenderSectionAsync("HeaderContent", required: false)
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
</head>
<body>
    <header>My site</header>

    <div class="container-xxl">
        @RenderBody()
    </div>

    <footer>My footer</footer>

    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

Everything else comes from the package: `HeaderContent` has the content of the head tag (title, css, meta tags), `RenderBody` is the forum with its menu and footer, and `Scripts` has the scripts. After an update there is nothing to change in this file. Don't copy `_Layout.cshtml` of the forum into your site.

See [Show the forum in the layout of your site](https://github.com/YAFNET/YAFNET/wiki/YAF.NET-Integration-in-to-an-existing-ASP.NET-Core-Application#step-5-show-the-forum-in-the-layout-of-your-site) for the options.

### Host application manages the accounts
If the application has its own login and account pages, set `HostManagesAccounts` in the `BoardConfiguration` section of the `appsettings.json`.

``` json
"BoardConfiguration": {
    "HostManagesAccounts": true
}
```

If the application also sets up ASP.NET Core Identity itself, call `AddYafCore` with `useHostIdentity: true`. The forum then does not add the default identity, the identity options and its authentication cookie. The identity options keep their defaults unless you set them. Add the `Identity.Application` cookie before calling `AddYafCore`, for example with `AddIdentity`, because the forum refreshes and ends sign-ins with it. To keep the accounts in your own tables, register your own `IUserStore<AspNetUsers>` and `IRoleStore<AspNetRoles>`; they replace the forum stores.

``` csharp
builder.Services.AddIdentity<AspNetUsers, AspNetRoles>()
    .AddUserStore<MyUserStore>()
    .AddRoleStore<MyRoleStore>();

builder.Services.AddYafCore(builder.Configuration, "/Forums", useHostIdentity: true);
```

If the application has its own middleware pipeline (e.g. a CMS), use `UseYafCoreForArea` instead of `UseYafCore`. It is called after the routing, authentication and authorization of the application, and the forum middlewares (security headers, session, install check, banned IPs, the forum languages, rate limiter...) only run for the forum requests: the pages of the area and the controllers, pages and hubs of the forum. The static files, forwarded headers and https redirection stay with the application. Middlewares of the application for the forum requests (e.g. to create the forum user of a signed in account) are added with `configureForumRequests`: they run after the install check, with the session, before the forum loads the user of the page.

``` csharp
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.RegisterAutofac();
app.UseYafCoreForArea(BoardContext.Current.ServiceLocator);
```

The login and register links of the forum go to the `Account/Login` and `Account/Register` pages of the forum area (with the `ReturnUrl`), redirect them to the pages of your application.

## Community Support Forum

See a real live YAF Forum by visiting the YetAnotherForum.NET community support forum: https://yetanotherforum.net/forums. Also, get your questions answered by the YAF community.

## License

Yet Another Forum.NET is licensed under the Apache 2.0 license. 


### Yet Another Forum Community Support

If you have any questions, please visit the YAF Community Support forum: [https://yetanotherforum.net/forums](https://yetanotherforum.net/forums), or visit the Wiki for More Informations.