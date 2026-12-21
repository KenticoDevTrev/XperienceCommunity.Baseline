
# XperienceCommunity.Baseline

Core Systems, Tools, and Structure to ensure a superior Kentico Website that's easy to migrate.

**NOTE** If you are developing in Xperience by Kentico, It may be more worthwhile to simply copy the Baseline elements into your project so you are not dependenty upon the Xperience Versin/Hotfix that these projects are in.  See the Goal and History section below for more.

**[View Installation Instructions and Starting Site Setup for Xperience by Kentico (to be updated to v3)](documentation/site/site-xbyk-setup.md)**

**[View Installation Instructions and Starting Site Setup for KX13 (version 2)](documentation/site/site-kx13-setup.md)**

Special thanks to my previous employer [Heartland Business Systems](https://www.hbs.net) who supported me as I created this baseline, adding things we all learned on projects into this (and other repositories) and allowing me to give them away to the Kentico Community. If you need a kentico partner to implement a Baseline project, I would definitely get in touch with them.

Also thanks to my other previous employer [Movement Mortgage](https://www.movement.com) who shares my desire to serve and bless others, and allowed me to get the Version 2 up that got things prepared for the Xperience by Kentico implementation.

Lastly thanks to my wife for bearing with me as i work way too hard on things.

## Please Star / Send a Linked In Message

If you use this repo, please send me a message or star the project, I put hundreds of hours into this project over the years, and sometimes hard to know if anyone actually uses it...

## Goal and History

The Baseline's goal is to provide a framework and tools that all sites need in order to succeed.

It started with Kentico Xperience 12 MVC and built out a lot of functionality that was missing.

It then evolved to support Kentico Xperience 13 MVC5, and then upgraded to MVC .net Core (v1.0.0)

Later it morphed into a structure that would make it easy for Kentico Xperience 13 sites to be able to upgrade to Xperience by Kentico (Kentico agnostic core functionality, then implemented in Kentico Xperience 13), and also got things ready for Xperience by Kentico (v2.0.0)

I was able to implement it in Xperience by Kentico (v2.3.0), which now provides a great turn-key solution for people looking to use Xperience by Kentico.  This has been updated through v2.11.2 (Refresh 31)

As Xperience continued to improve and create built in resources, and as Kentico 13 officially sunsetted, a final version 3 is now being worked on which is for Xperience by Kentico Only.

### Upgrading from v2

The Project structure greatly simplified in V3, since we no longer needed to support a Dual Platform (KX13 and Xperience by Kentico).  Since the Project Name and dll has changed, please make sure to update your @addTagHelpers as below:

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

Also remove any `using Core.Interfaces` as this was replaced with the more common `using Core.Models`

Because of the simplified structure as well, you should only need to install 1-2 nuget packages:

**XperienceCommunity.Baseline.[Foo].Xperience** On whichever project inherits the `Kentico.Xperience.WebApp` Nuget Package
**XperienceCommunity.Baseline.[Foo].Xperience.Admin** On whichever project inherits the `Kentico.Xperience.Admin` NugetPackage (if the package HAS an admin).

Since the Admin package always inherits from it's **XperienceCommunity.Baseline.[Foo].Xperience** package, you can optionally just install the Admin package if there is one, otherwise just install the normal one.

There are optional Agnostic **XperienceCommunity.Baseline.[Foo].Generic** and **XperienceCommunity.Baseline.[Foo].Generic.Models** packages if you have kentico agnostic libraries, or if you want to use these for non-Xperience projects.

Then, check for any build errors as Obsoleted methods will be removed, and some features may be gone as they are replaced with Xperience Native Functionality.

### Final Baseline v2 - Future v3

Version 2.10 is the final version of the Baseline that features "Dual Support" for Kentico Xperience 13 and Xperience by Kentico.  In 2026, we plan on creating a brand new Baseline that will be Xperience Only, and will focus on leveraging all the new Xperience Features without all the complex Project Structure / Hacks / "Kentico Agnostic" projects since people will no longer are developing on Kentico Xperience 13 (or at least shouldn't be).  Version 3 will also be built in .net 10.

### Documentation

Documentation is my next goal, I'll be focusing on the Xperience by Kentico at this point as you should be building on that platform vs. KX13.

**See more about the design principle in my talk ['Patterns for an easy-to-migrate and easy-to-maintain website'](https://www.kentico.com/presentation/patterns-for-an-easy-to-migrate-and-easy-to-mainta)**

## Current Version: 2.x

As each refresh is launched, the baseline is being updated to the latest Xperience Refresh.  Below is a table of the Baseline version to the Refresh

Baseline => Xperience
- v2.11 => 31.1.2
- v2.10 => 31.0.0
- v2.9 => 30.6.3
- v2.8 => 30.5.4
- v2.7 => 30.4.0
- v2.6.1 => 30.3.0
- v2.5 => 30.2.0
- v2.4 => 30.1.0
- v2.3 => 30.0.0


## Version: 2.11 (June 20, 2026)

Small update to the Baseline to go to Xperience refresh 31.1.2.  Adding so a key missing functionality (visibility conditions on forms) can be included in this support. This will be the final version of the Baseline v2 (except bug fixes), too much of the API and core functionality around Roles and such are changing beyond this.  I will be creating a slimmer, Xperience by Kentico only version over the next year, although feel free to pick apart this project for your own needs.  It MAY function fine with higher versions, i just haven't tested...

## Version: 2.10 (December 17, 2025)

Xperience released it's version 31.0.0 Refresh (with .net 10 support) as well as the final refresh for Kentico Xperience 13.0.197 with .net 10 support.  

## Version: 2.9 (September 9, 2025)

There was a bug in the Membership roles that caused Database connections to not close.  This update brings it up to Hotfix 30.6.3 as well as fixes the reference to that.

## Version: 2.3 (December 22, 2024)

Version 2.3 is built on .net 8.0 and supports both Kentico Xperience 13.0.131+ as well as Xperience by Kentico 30.0.0.  All modules except Ecommerce have been implemented.

Migration from Kentico Xperience 13 to Xperience by Kentico though still may prove a little tricky, as all the functionality is there, but some data has been moved around to align with Xperience by Kentico (ex using Content Assets vs. Media Files, using Reusable Schemas instead of NodeCustomData, etc)

Reach out to me if you need ideas and help.

## Version: 2 (Transitional, January 1, 2024)

Version 2 (nuget packages 2.X.X) is built on .net 8.0, and support Kentico Xperience 13.0.131+ (.net 8 support). The starting site (starting-site/kx13) will exclude jQuery by default, and has been refactored to be more aligned with Xperience by Kentico.

If you are using a current version of the Baseline and wish to migrate to Version 2.3, please see the [Version 2 Changes Log and Migration readme](https://github.com/KenticoDevTrev/XperienceCommunity.Baseline/blob/master/Version2ChangeLogAndMigration.md)

## Version 1 (Retired)

Version 1 (nuget packages 1.X.X) is built on .net 6.0, and supports Kentico Xperience 13.0.5 (.net 6 support) and onwards. The starting site (starting-site/kx13) should only be used for Kentico Xperience 13.0.5 through Kentico Xperience 13.0.130, as in hotfix 131 new features were implemented and form javascript files changed.  You may continue to use version 1 at and 13.0.130 if you re-copy the [updated javascript files](https://github.com/KenticoDevTrev/XperienceCommunity.Baseline/tree/master/starting-site/kx13/MVC/FrontEndDev/js/bundles/form-bundle).

If you wish to access the Version 1 starting site, or any code for version 1, or submit a bug fix for version 1, please use the [master-v1 branch](https://github.com/KenticoDevTrev/XperienceCommunity.Baseline/tree/master-v1)

## Questions

If you have questions, please reach out to me at tfayas(at)gmail
