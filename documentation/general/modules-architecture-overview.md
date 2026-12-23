# Modules and Structure

## Plug and Play Modules

The Baseline was designed in a 'plug and play' mindset, featuring a Core module along with Feature modules.  While the Core is required, the rest you can pick and choose based on your site's needs.  Below is an overview of the Modules, and each module will have additional documentation around the Features, Models, Interfaces, and Customization Points.

## Modules

- **Core**: Contains Core Systems, including Object, Page/Content Item, User, Media, Category, Localization and Page Meta Data systems.
- **Navigation**: Contains systems for Main Navigation, Secondary Navigations, Breadcrumb, and Sitemap handling.
- **Account**: Contains systems for Site Member (Registration, Log In via Forms or Oath, Password Reset, 2-Factor Authentication, etc)
- **Localization**: Contains additional helpers for Localized Categories
- **Search**: Site Search Implementation (Lucene).
- **TabbedPages**: Systems to allow you to use Kentico's Page Builder to load other page's content within another page's rendering, often associated with a Tabbed Page

## Architecture of Modules

The updated architecture is designed to be for Xperience by Kentico Only.
Each Module contains (roughly) the following libraries, which are each separate packages (`XperienceCommunity.Baseline.LIBRARYNAME`)

**NOTE**: Obviously, the Core module won't have the additional Core.____ reference, as itself is the Core Module.  All other modules though reference the Core.

**Kentico Agnostic Libraries**

These are the libraries shared between the Xperience by Kentico libraries, and have no references to Kentico itself.  Not all modules have these, and they 
primarily exist only if they have content that may be usable in an Xperience by Kentico Agnostic environment.

- **____.Generic.Models**
  - Contains Models and Interfaces that are Xperience Agnostic (not all have these)
  - References:
    - Core.Generic.Models
- **____.Generic**
  - Contains any Kentico Agnostic Implementations, Code, Extensions, components, etc.
  - References:
    - Core.Generic
    - ____.Models

**Kentico Specific Libraries**

Along with the above, there will be Libraries which are Kentico Specific

- **____.Xperience**
  - Contains the Generated code files, Implementations, Tag Helpers, View Components, or any other Xperience specific items.
  - References:
    - Core.Xperience
- **____.Xperience.Admin**
  - Admin customization items.  Not always applicable to every module.
  - References:
    - Core.Xperience.Admin
    - ____.Xperience

## Starting Site Architecture

The Baseline also comes with a Starting Site that follows a similar structure.  There are some project separations, which are not 100% vital, and you could merge them together in their inheritance order if you wish.

- **Site.Models**
  - Kentico Agnostic Models and Interfaces used in your Site
    - References
      - Core.Generic.Models
      - ____.Generic.Models (any number of the features)
- **Site.Xperience**
  - Implementations, Extension, View Components, Tag Helpers concerning primarily Xperience items.
  - References
    - Site.Models
    - Kentico.Xperience.WebApp
    - Core.Xperience
    - ____.Xperience (any number of features)
- **XperienceAdmin**
  - Admin Customizations
  - References
    - Site.Xperience
    - Kentico.Xperience.Admin
    - Core.Xperience.Admin
    - ____.Xperience.Admin
- **MVC**
  - The main project, contains more site focused Features, middleware hookups, etc.
  - Features, Page Templates, Implementation code, etc can all go here if you wish.
    - References
      - Site.Xperience
      - XperienceAdmin
