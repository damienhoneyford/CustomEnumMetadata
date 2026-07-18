# Custom Enum Metadata

Adding custom metadata to an enum is easy, you just create an `Attribute` and apply it to your enum values as needed.

**Using** that metadata at runtime, however, has always been more tricky. The 'easiest' way is to use the `GetCustomAttributes`
method in the Reflection API, but it's not succinct or performant.

That's the problem this library aims to solve, using Source Generation and
[Extension Members](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods) to make your
metadata quick and easy to use whilst avoiding the performance penalties of Reflection and even making it Native AOT friendly
in the process.

![Static Badge](https://img.shields.io/badge/-8%2B-blue?logo=dotnet&logoColor=white&labelColor=%23512BD4)
![Static Badge](https://img.shields.io/badge/C%23-14%2B-blue?labelColor=%23512BD4)
![GitHub License](https://img.shields.io/github/license/damienhoneyford/CustomEnumMetadata)
[![NuGet Version](https://img.shields.io/nuget/v/%20Dahonoss.CustomEnumMetadata)](https://www.nuget.org/packages/Dahonoss.CustomEnumMetadata)


### How to get it

Simply add the NuGet Package to the Project(s) with your enum(s):
```
dotnet add package Dahonoss.CustomEnumMetadata
```

> 📝 Because this package is a Source Generator, you will need to add it directly to **any** project you have enums in
> that you want to include the additional functionality for.

### Simple Example
```csharp

// Your custom metadata type
[CustomMetadataProvider]
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class ExtendedColorDataAttribute : Attribute
{
    public string[] Shades { get; set; }
}

// Your enum, attributed with your metadata as required
[HasCustomMetadata]
public enum Color
{
    [ExtendedColorData(Shades = ["Burgundy", "Crimson"])]
    Red,
    [ExtendedColorData(Shades = ["Forest, "Lime"])]
    Green,
    [ExtendedColorData(Shades = ["Azure", "Navy"])]
    Blue,
    [ExtendedColorData(Shades = ["Canary", "Mustard"])]
    Yellow
}

// Traditional Reflection Approach

var colorType = typeof(Color);
var greenMember = colorType.GetMember("Green");
var attribute = greenMember?.GetCustomAttribute<ExtendedColorData>();
var shade = attribute?.Shades.First();

// Using Custom Enum Metadata

var shade = Color.Green.GetShades().First();

```
## Detailed Usage

The following Attributes are defined by this package and will be available in any Project you add it to.

### HasCustomMetadataAttribute

Applying this Attribute to your enumerated type will enable the generation of an Extension class for it which
provides the methods required to access your metadata at runtime.

The following options can be specified on the `HasCustomMetadataAttribute`:

#### IncludeStandardEnumMethods

When enabled (defaults to `true`), standard methods such as `Parse`, `TryParse`, `GetValues`, etc. from the
`Enum` class will be included in the Extension class, making them directly useable from your enumerated type, e.g.

```csharp
var color = Color.Parse("blue", ignoreCase: true); // Color.Blue
var colorName = color.GetName();                   // "Blue"
```

> 📝 Some methods (e.g. `Parse()`, `TryParse()`) simply wrap the functionality in the `Enum` class, whilst
> others (e.g. `GetName()`, `GetValues()`) have been re-implemented to provide more optimal results.

#### ExplicitMetadataProviders

Creating your own custom Metadata Provider (Attribute) is the most powerful way to enhance your enumerated
types with metadata, but sometimes it's overkill, so to enable an existing Attribute class to be used as a
Metadata Provider you can simply specify its `Type` and any valid properties* on it will be made available
as metadata on your enumerated type, e.g.

```csharp
using System.ComponentModel;

// I just want a description, so lets use the DescriptionAttribute and save ourselves some effort
[HasCustomMetadata(ExplicitMetadataProviders = [typeof(DescriptionAttribute)])]
public enum Porridge
{
    [Description("This porridge is too hot")]
    Large,
    [Description("This porridge is too cold")]
    Medium,
    [Description("This porridge is just right")]
    Small
}

var description = Porridge.Large.GetDescription(); // "This porridge is too hot"
```

### CustomMetadataProviderAttribute

Applying this Attribute to your own Attribute class makes it implicitly available as a Metadata Provider, meaning
that you don't have to specify its type on the `HasCustomMetadataAttribute`.  Any valid properties* on it will
be made available as metadata on your enumerated type.

Originally your Custom Metadata Providers had to reside in the same Assembly as your enumerated types, but this
restriction was removed in v1.0.1.

### AlternativeIdentifierAttribute

Applying this Attribute to a `string` or `string[]` property on your Metadata Provider class causes several
additional methods to be included in the generated Extension class that allow the metadata values to be used as
though they were textual identifiers which can be used to look-up values from the enumerated type.

When multiple values are included via a `string[]` property, the first ordinally is considered the Primary and
any others are Secondary.

```csharp
[CustomMetadataProvider]
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class ExtendedColorDataAttribute : Attribute
{
    // Use ExplicitSingularOrPluralName to override the default naming of
    // the singular version of the property Shades (which would be "Shade"),
    // giving us methods named 'ParseColor' and 'GetColor' rather than
    // 'ParseShade' and 'GetShade'
    [AlternativeIdentifier(ExplicitSingularOrPluralName = "Color")]
    public string[] Shades { get; set; }
}

[HasCustomMetadata]
public enum Color
{
    [ExtendedColorData(Shades = ["Red", "Burgundy", "Crimson"])]
    Red,
    [ExtendedColorData(Shades = ["Green", "Forest", "Lime"])]
    Green,
    [ExtendedColorData(Shades = ["Blue", "Azure", "Navy"])]
    Blue,
    [ExtendedColorData(Shades = ["Yellow", "Canary", "Mustard"])]
    Yellow
}

var color = Color.ParseColor("Lime"); // Color.Green
var primaryShade = color.GetColor();  // "Green"
var allShades = color.GetShades();    // ["Green", "Forest", "Lime"]
```

> 📝 `Parse` and `TryParse` methods are generated for both `string` and `ReadOnlySpan<char>` inputs, mirroring
> the capabilities of the standard `Enum.Parse` and `Enum.TryParse` functionality.

The following options can be specified on the `AlternativeIdentifierAttribute`:

#### ExplicitSingularOrPluralName

Some of the additional methods generated for Alternative Identifiers require using the 'opposite grammatical number'
for their name, i.e. a plural when using a `string` property or a singular when using a `string[]`.  When the in-built
generation of this name is not sufficient or to your liking you can use the `ExplicitSingularOrPluralName` property
to specify one of your choice instead.

### MetadataValueAttribute / MetadataValueAttribute\<T>

This Attribute allows you to customise the generated code for the associated metadata value, including changing the
resulting Type of the metadata.

The following options can be specified on the `MetadataValueAttribute`:

#### Type / Type Argument

Since enumerated types have [limitations on what data they can contain](https://learn.microsoft.com/en-us/dotnet/standard/attributes/applying-attributes#valid-attribute-arguments)
the Type property (Type argument on `MetadataValueAttribute<T>`) allows you to convert a metadata value in `string` format
to an otherwise unsupported Type, e.g. a `decimal`, `Guid`, `DateTime`, etc.  It works via the
[`IParsable<TSelf>`](https://learn.microsoft.com/en-us/dotnet/api/system.iparsable-1) interface, meaning that the Type
specified has to implement this interface, otherwise a compile time error will be raised.

> 📝 A number of conversions for in-built types are done at compile-time*, reducing the cost of them when using the values
> at runtime.

```csharp
[CustomMetadataProvider]
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class AdditionalInfoAttribute : Attribute
{
    public string Hostname { get; set; }

    [MetadataValue(Type = typeof(System.Net.IPAddress)]
    public string IpAddress { get; set; }

    [MetadataValue<TimeOnly>]
    public string[] OffPeakHours { get; set; }
}

[HasCustomMetadata]
public enum LocalServers
{
    [AdditionalInfo(Hostname = "BigNASty", OffPeakHours = ["18:00", "06:30])]
    FileStorageNas,
    [AdditionalInfo(Hostname = "Jeeves")]
    HomeAssistant
}

var hostname = LocalServers.FileStorageNas.GetHostname();         // "BigNASty"
var offPeakHours = LocalServers.FileStorageNas.GetOffPeakHours(); // [ TimeOnly(18, 0), TimeOnly(6, 30)]
```

#### CultureName

Using the `CultureName` option allows you to control the `IFormatProvider` used during the conversion process, both at
compile time and runtime.  The default is to use the value set as `CultureInfo.CurrentCulture` at compile time during
runtime to ensure consistent behaviour.

#### RuntimeConversionOnly

When a `Type` specified as the conversion target is supported, its value will be automatically converted during
source generation, reducing the runtime cost of getting the value.  In some cases it may be preferable for this
not to happen, in which case the `RuntimeConversionOnly` option can be set to `true` which will force the conversion
to happen at the point you get the metadata value.

> 📝 Setting this option to `true` when `CultureName = null` causes the runtime value of `CultureInfo.CurrentCulture`
to be used during conversions.

## FAQs

1.  *What are 'valid properties' for exposing metadata?*  
    Any `public` property with a getter is considered a valid property.
2.  *Does my enumerated type have to be `public` if the properties do?*  
    No, the enumerated type can be either `public` or `internal`.
3.  *Can I use positional arguments (constructor arguments) on my Metadata Provider callsite or do they have to be named?*  
    Positional arguments are supported, but **must** have the same Name (bar case) and Type as a 'valid property'.
4.  *Can I have multiple Metadata Providers for an enumerated type's value?*  
    Yes, you can have any number of Metadata Providers, mixing Custom Metadata Providers and Explicit Metadata Providers if required.
5.  *What happens if I have multiple Metadata Providers with the same property Name?*  
    Only the first is used (based on the first enum value it is used on), the rest are ignored and a warning will be emitted to advise.
6.  *Can I have multiple, different Alternative Identifier properties?*  
    Yes, absolutely, both on the same Metadata Provider and across different Metadata Providers.
7.  *What happens if I specify the same Alternative Identifier value for multiple enum values?*  
    This is only valid if the value is for different Alternative Identifier properties, otherwise an error will be emitted, alerting you to the fact.
8.  *Can I convert an Alternative Identifier to another type, e.g. `Guid`?*  
    No, Alternative Identifiers have to be `string`-based.
9.  *Can I convert a metadata value to a complex type like a `Dictionary` or custom class?*  
    You can convert to any type that implements `IParsable<TSelf>`, so you could create a `Dictionary`-derivative or custom class that
    implements it and use that as a conversion target, but it may not be the most performant as it would call your `IParsable`'s `Parse`
    method every time you read that metdata at runtime.
10. *Why does it require C# 14 or higher?*  
    Due to the fact it uses [Extension Members](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)
    which were only added to the language in v14.
11. *Do I need to use .NET 10 in order to use this functionality?*  
    Strictly speaking, no.  It is possible to target an older version of .NET, but you would have to build with the .NET 10 SDK and explicitly set the
    `LaguageVersion` of your project to 14 or higher, or use `latest`.  This definitely works on .NET 9 and 8, possibly with earlier versions too but
    since earlier versions are no-longer officially supported any more I cannot guarantee that.

## Revision History

### Version 2.0.0

- Alternative Identifier naming fix when using multiple values **[Breaking]**
- Added checks for several possible naming issues **[Breaking]**
- Added check for Metadata conversion to native Attribute data types
- Made generated Extension class partial to allow for user augmentation
- Multiple smaller bug fixes
- Lots more unit tests

### Version 1.0.1

- Added `MetadataValueAttribute<T>`, which provides a more succinct way of declaring type conversions for your metadata
- Added support for Custom Metadata Providers declared in other Assemblies
- Minor fixes
- More unit tests

### Version 1.0.0

- Initial version

## Notes

- The icon used for the package is from [Flaticon](https://www.flaticon.com/free-icons/metadata)
- Various code files and snippets included within this package are from Open Source projects
