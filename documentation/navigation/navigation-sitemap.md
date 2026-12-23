# Sitemap

Sitemaps are also a common part of websites and should be well supported.

The Navigation contains a [SiteMapController](../../src/Navigation/Navigation.Xperience/Features/Sitemap/SiteMapController.cs) that leverages the `ISiteMapRepository` to generate a sitemap.

## Rendering and `SitemapNode`

If you wish to build out any custom Sitemap rendering, you can use the `SitemapNode` class, and the static function `SitemapNode.GetSitemap(arrayOfSitemapNodes)` which will convert it to the proper format, including the proper xml declarations

```csharp

public async Task<ActionResult> IndexAsync()
{
    var nodes = new List<SitemapNode>();

    // Should customize if you want your own thing, options no longer supported.
    nodes.AddRange(await _siteMapRepository.GetSiteMapUrlSetAsync());

    // Now render manually, sadly the SimpleMVCSitemap disables output cache somehow
    return Content(SitemapNode.GetSitemap(nodes), "text/xml", Encoding.UTF8);
}

```

## Default Implementation 

For Xperience by Kentico, the default [ISiteMapRepository](../../src/Navigation/Navigation.Xperience/Repositories/Implementations/SiteMapRepository.cs) implementation has the following logic for it's methods:

- **GetSiteMapUrlSetAsync**
    - Retrieves all WebPages that inherit the Resuable Field Schema `IBaseMetadata`, as well as any `Navigation` Page Types, filters out any non public items, and then either allows you to customize the casting through your own implementation of `ISiteMapCustomizationService` or uses the default logic to convert.  Additionally adds any custom SitemapNodes from `ISiteMapCustomizationService.GetAdditionalSitemapNodes` that you implement.
- **GetSiteMapUrlSetAsync(SiteMapOptions)**
    - NOT IMPLEMENTED, WILL THROW EXCEPTION.  Just no way with the APIs to accomplish this, and honestly probably not a great way to go about it anyway.

Remember, the default logic works great, but you may need to customize and overwrite the default [ISiteMapCustomizationService Implementation](../../src/Navigation/Navigation.Xperience/Services/Implementations/DefaultSiteMapCustomizationService.cs) to achieve what you wish.

### ISiteMapService
If all else fails, remember you can also use the [ISiteMapService](../../src/Navigation/Navigation.Xperience/Services/ISiteMapService.cs) to convert your own IContentQueryDataContainers, this is the same thing that is used in the default Sitemap logic to parse the items and calls the same customization points for parsing items.