
# Baseline Version 3

Version 3 comes in 2 flavors.  3.0.0 and 3.1.0
  

**Minimum Requirements**

1. Kentico Xperience 32.0.2
2. .Net 10.0 solution  

## Change Overview

Version 3.0.0 supports both the Xperience MemberRoleMembers (built in as of 31.2) and the older XperienceCommunity.MemberRoles (MemberRoleTags).  If you use MemberRoleTags, then use this version as a transition to 3.1.0

Version 3.1.0 only supports Xperience MemberRoleMembers.

From Version 2, this version had the following items modified / changed:

1. Supports Xperience by Kentico ONLY.
2. Removed [Obsolete] methods and fields that related to KX13
3. Updated all packages to 32.0.2 and .net 10 (except the XperienceCommunity.ImageProcessing)
4. Recreated / Simplified the packages, this will require updating your @addTagHelper tags (see below)
5. An updated to the XperienceCommunity.ChannelSettings module now requires the IEventLogService to be passed into the `ChannelCustomSettingsPage`, you'll need to inject that and add that to the constructor.
6. Remove namespace  `Core.Interfaces` as this was replaced with the more common `Core.Models`
6. Fixed namespace one of the `Implementations` namespaces that was missing the s (you may get errors of a `using XXX.XXX.Implementation` not found, just add the s at the end)

# Changelog / Migration

## Obsolete
Check your code for any errors from the removal of the obsolete code.  Hopefully you never used them.

## Update Package Reference

Since we are now only supporting Xperience by Kentico, here is the new structure (with the lower levels inheriting from the above).

**XperienceCommunity.Baseline.[Foo].Generic.Models** - If found, contains a Kentico Agnostic Models.  Can ignore unless you have agnostic libraries you want to use it on.
**XperienceCommunity.Baseline.[Foo].Generic** - If found, contains a Kentico Agnostic Library/Razor Components.  Can ignore unless you have agnostic libraries you want to use it on.
**XperienceCommunity.Baseline.[Foo].Xperience** - Add this on whichever project inherits the `Kentico.Xperience.WebApp` Nuget Package
**XperienceCommunity.Baseline.[Foo].Xperience.Admin** - Add this on whichever project inherits the `Kentico.Xperience.Admin` NugetPackage (if the package HAS an admin).

Since the Admin package always inherits from it's **XperienceCommunity.Baseline.[Foo].Xperience** package, you can optionally just install the Admin package if there is one, otherwise just install the normal one.

Also, ***Make sure to install the Xperience/Xperience.Admin packages on a Library that uses the `<Project Sdk="Microsoft.NET.Sdk.Razor">...</Project>` type, otherwise any razor components won't carry down!

## @addTagHelper updates

Check for any of the following Tag Helpers and update them to their corresponding one.

```

@addTagHelper *, XperienceCommunity.Baseline.Core.RCL => @addTagHelper *, XperienceCommunity.Baseline.Core.Generic
@addTagHelper *, XperienceCommunity.Baseline.Core.Xperience => @addTagHelper *, XperienceCommunity.Baseline.Core.Xperience

@addTagHelper *, XperienceCommunity.Baseline.Search.RCL => @addTagHelper *, XperienceCommunity.Baseline.Search.Xperience.Generic
@addTagHelper *, XperienceCommunity.Baseline.Search.RCL.Xperience => @addTagHelper *, XperienceCommunity.Baseline.Search.Xperience.Generic

@addTagHelper *, XperienceCommunity.Baseline.Navigation.RCL => @addTagHelper *, XperienceCommunity.Baseline.Navigation.Generic
@addTagHelper *, XperienceCommunity.Baseline.Navigation.RCL.Xperience => @addTagHelper *, XperienceCommunity.Baseline.Navigation.Xperience

@addTagHelper *, XperienceCommunity.Baseline.Account.RCL => @addTagHelper *, XperienceCommunity.Baseline.Account.Generic
@addTagHelper *, XperienceCommunity.Baseline.Account.RCL.Xperience => @addTagHelper *, XperienceCommunity.Baseline.Account.Xperience

@addTagHelper *, XperienceCommunity.Baseline.TabbedPages.RCL => Removed
@addTagHelper *, XperienceCommunity.Baseline.TabbedPages.RCL.Xperience => @addTagHelper *, XperienceCommunity.Baseline.TabbedPages.Xperience

```
  
## 10 New Starter Site

The starter site was reworked slightly for the new version.

The main things changed were:

1. Updated to .net 10.0
2. Updated nuget packages to Baseline v3.1.0
  
With these changes, a basic home page (with some sample bootstrap content) was able to get 100% performance metric on Lighthouse, which should mean your starting point for your site will be 100%.