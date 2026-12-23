# Site.Models
This is optional, you can elect to remove this project and just have Site.Xperience, XperienceAdmin, and MVC.  Purpose is to have Kentico Agnostic Models.

This should contain:
* Kentico Agnostic Models (usually not View Models though)
* Enumerators
* Extension Methods
* Repository and Service Interfaces (if you want them agnostic)

This Library should *NOT* reference Kentico in any fashion.

This library should reference:
* `XperienceCommunity.Baseline.Core.Generic.Models` Package (along with any other `XperienceCommmunity.Baseline._____.Generic.Models`)