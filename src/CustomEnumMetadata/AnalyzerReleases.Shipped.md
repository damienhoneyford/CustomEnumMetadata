## Release 1.0

### New Rules

Rule ID | Category      | Severity | Notes
--------|---------------|----------|----------------------------------------------------------------------------------
CEM000  | Enum Metadata | Error    | C# Language version too low
CEM001  | Enum Metadata | Warning  | Metadata is already defined on another Metadata Provider
CEM002  | Enum Metadata | Warning  | Metadata Property cannot be determined when using Constructor parameters
CEM003  | Enum Metadata | Error    | Alternative Identifiers have to be `string` or `string[]`
CEM004  | Enum Metadata | Error    | Alternative Identifiers cannot be `null`
CEM005  | Enum Metadata | Error    | Alternative Identifier has already been defined
CEM006  | Enum Metadata | Error    | Metadata Provider is not an `Attribute` class
CEM007  | Enum Metadata | Error    | Metadata can only be converted from `string` or `string[]`
CEM008  | Enum Metadata | Error    | Metadata conversion must be via an `IParsable<TSelf>` type
CEM009  | Enum Metadata | Error    | Metadata could not be converted to the specified type
CEM010  | Enum Metadata | Warning  | Custom Metadata Provider doesn't need to be explicitly registered
CEM011  | Enum Metadata | Error    | Target enumerated type must be `internal` or `public`
CEM012  | Enum Metadata | Error    | Explicit singular/plural metadata name must be provided
CEM013  | Enum Metadata | Error    | Explicit singular/plural metadata name must be unique
CEM014  | Enum Metadata | Error    | Explicit singular/plural metadata name must be valid C# identifier
CEM015  | Enum Metadata | Error    | Metadata name cannot be a Standard Enum method name
CEM016  | Enum Metadata | Error    | Metadata conversion type is invalid or redundant
