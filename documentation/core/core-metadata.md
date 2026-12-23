# Page Metadata

Web Pages need metadata in order help search engineers and users find and share your pages.

The Baseline has a `PageMetaData` model and various retrieval systems to help get and render this information, in many cases automatically.

## PageMetaData

The `PageMetaData` class contains the core elements of your page.

- Title
- Keywords
- Description
- Thumbnail (url of the OG Image)
- CanonicalUrl
- NoIndex (if true, then robots should not scan)

You can create your own model, or retrieve it based on the current page and/or the specified page.


## Xperience by Kentico IBaseMetadata Reusable Schema

Since Xperience by Kentico doesn't have the Metadata OOB, the baseline includes the IBaseMetadata which you can apply to any page type, this will provide the fields needed for rendering.

## IMetaDataRepository

This retriever allows you to get the current page or the specified page's MetaData.  There is an optional Thumbnail property that you can set to add the thumbnail, and in many cases this image may be something custom with each content type (ie a Blog Article's Hero Image, or a Product's image).

### Xperience by Kentico

1. Checks if the page is of type `IBaseMetadata` for...
    - MetaData_Title
    - MetaData_Description
    - MetaData_Keywords
    - MetaData_NoIndex
    - MetaData_OGImage
2. Then, if nothing there, falls back to...
    - ContentItemLanguageMetadataDisplayName (for Title)

## Rendering Metadata (ViewComponents)

To render Metadata, the Baseline comes with 2 components:

**ManualPageMetadata**

This component allows you to pass a manually created `MetaData` model.

```html
<manual-page-metadata x-meta-data=@MyMetadata />
```

**PageMetaData**

This page automatically looks to the current page context and renders out the metadata (as long as the Manual Page Metadata was not already called)

```html
<page-meta-data />
```