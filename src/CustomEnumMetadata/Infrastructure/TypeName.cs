using Microsoft.CodeAnalysis;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Dahonoss.CustomEnumMetadata.Infrastructure;

/// <summary>
/// Represents the name of a Type, potentially including any qualifying Namespace,
/// along with some basic information about it
/// </summary>
internal sealed class TypeName : IFormattable
{
    private static readonly TypeName GenericTypeParameterT = new(ImmutableArray.Create(TypeNamePart.GenericTypeParameterT), default, "T", SpecialType.None, TypeKind.TypeParameter, default);
    private static readonly TypeName NullableT = new(TypeNamePart.NullableT, new(0, 3), "Nullable", SpecialType.System_Nullable_T, TypeKind.Struct, GenericTypeParameterT);

    private readonly ImmutableArraySegment<TypeNamePart> _nameParts;
    private readonly Range _namespaceNameRange;

    private TypeName(ImmutableArraySegment<TypeNamePart> nameParts, Range namespaceNameRange, string name, SpecialType specialType, TypeKind typeKind, params IReadOnlyCollection<TypeName>? genericParamsOrArgs)
    {
        _nameParts = nameParts;
        _namespaceNameRange = namespaceNameRange;
        Name = name;
        SpecialType = specialType;
        TypeKind = typeKind;
        GenericArguments = genericParamsOrArgs switch
        {
            ImmutableArray<TypeName> { IsDefaultOrEmpty: true } => [],
            ImmutableArray<TypeName> existing => existing,
            null or { Count: 0 } => [],
            _ => [.. genericParamsOrArgs]
        };
        IsArray = typeKind == TypeKind.Array;
        IsGeneric = !GenericArguments.IsDefaultOrEmpty;
        if (IsGeneric)
            IsGenericDefinition = GenericArguments.All(static a => a.TypeKind == TypeKind.TypeParameter);
        HasNamespace = !namespaceNameRange.Equals(default);
    }

    /// <summary>
    /// Gets the name of the Type
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets a value which indicates whether the associated Type is 'well known' or
    /// has special significance within the framework
    /// </summary>
    public SpecialType SpecialType { get; }

    /// <summary>
    /// Gets a value which indicates what kind the associated Type is
    /// </summary>
    public TypeKind TypeKind { get; }

    /// <summary>
    /// Gets a value which indicates the number of dimensions in an Array Type
    /// </summary>
    public int Rank
    {
        get => TypeKind == TypeKind.Array
            ? field
            : throw new InvalidOperationException();
        init;
    }

    /// <summary>
    /// Gets a value which indicates the number of Generic Arguments the Type has
    /// </summary>
    public int Arity => GenericArguments.Length;

    /// <summary>
    /// Gets the <see cref="TypeName"/> of the Type that contains the Type represented
    /// by this <see cref="TypeName"/>, if it is a Nested Type
    /// </summary>
    public TypeName? ContainingType { get; init; }

    /// <summary>
    /// Gets the <see cref="TypeName"/> of the Generic Definition (if any) for the Type
    /// represented by this <see cref="TypeName"/>
    /// </summary>
    public TypeName? OriginalDefinition { get; init; }

    /// <summary>
    /// Gets an <see cref="ImmutableArray{T}"/> containing the <see cref="TypeName"/> for
    /// each of the Generic Arguments or Parameters if this is a Generic Definition
    /// </summary>
    public ImmutableArray<TypeName> GenericArguments { get; }

    /// <summary>
    /// Gets a value which indicates the nullability of the <see cref="TypeName"/> if it
    /// is a Reference Type
    /// </summary>
    public NullableAnnotation NullableAnnotation { get; init; }

    /// <summary>
    /// Gets the <see cref="TypeName"/> of the Element if this is an Array Type or
    /// <see langword="null"/> otherwise
    /// </summary>
    public TypeName? ElementTypeName { get; init; }

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents an Array Type
    /// </summary>
    [MemberNotNullWhen(true, nameof(ElementTypeName))]
    public bool IsArray { get; }

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents a Generic Type
    /// </summary>
    public bool IsGeneric { get; }

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents the Definition
    /// of a Generic Type or whether it is a Constructed Generic Type
    /// </summary>
    public bool IsGenericDefinition { get; }

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents a Nested Type
    /// </summary>
    public bool IsNested => ContainingType is not null;

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents a Value Type
    /// </summary>
    public bool IsValueType => TypeKind is TypeKind.Struct or TypeKind.Enum;

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> represents a Reference Type
    /// </summary>
    public bool IsReferenceType => !IsValueType;

    /// <summary>
    /// Denotes whether this <see cref="TypeName"/> has a Namespace
    /// </summary>
    public bool HasNamespace { get; }

    /// <summary>
    /// Gets the Fully Qualified name for this <see cref="TypeName"/>, optionally
    /// excluding the Global Namespace
    /// </summary>
    /// <param name="omitGlobalNamespace">
    /// Specifies whether to exclude the Global Namespace
    /// </param>
    /// <returns>
    /// A <see cref="string"/> representation of the <see cref="TypeName"/>
    /// </returns>
    public string GetFullName(bool omitGlobalNamespace = false)
    {
        if (IsGeneric && OriginalDefinition?.SpecialType == SpecialType.System_Nullable_T && Arity == 1)
            return $"{GenericArguments[0].GetFullName(omitGlobalNamespace)}?";

        int skipPart = -1;
        var parts = _nameParts.Where((p, idx) =>
        {
            if (idx == skipPart)
                return false;

            if (omitGlobalNamespace && p.IsGlobalNamespace)
            {
                // Include the '::'
                skipPart = idx + 1;
                return false;
            }
            return true;
        });

        return string.Concat(parts);
    }

    /// <summary>
    /// Gets the name for this <see cref="TypeName"/>, excluding the Namespace but
    /// including any Generic arguments (or parameters) and Array specifiers
    /// </summary>
    /// <param name="omitGlobalNamespace">
    /// Specifies whether to exclude the Global Namespace from any Generic
    /// arguments
    /// </param>
    /// <returns>
    /// A <see cref="string"/> representation of the <see cref="TypeName"/>, sans
    /// the Namespace
    /// </returns>
    public string GetTypeNameOnly(bool omitGlobalNamespace = false)
    {
        if (IsGeneric && OriginalDefinition?.SpecialType == SpecialType.System_Nullable_T && Arity == 1)
            return $"{GenericArguments[0].GetTypeNameOnly(omitGlobalNamespace)}?";

        if (!HasNamespace && Arity == 0)
            return GetFullName();

        var parts = _nameParts[(_namespaceNameRange.End.GetOffset(_nameParts.Count) + 1)..];

        if (!omitGlobalNamespace)
            return string.Concat(parts);

        return string.Concat(GetNamePartsExcludingGlobalNamespace(parts));

        static IEnumerable<string> GetNamePartsExcludingGlobalNamespace(ImmutableArraySegment<TypeNamePart> nameParts)
        {
            for (int i = 0; i < nameParts.Count; i++)
            {
                ref readonly var part = ref nameParts.ItemRef(i);
                if (part.IsGlobalNamespace)
                {
                    // Skip the following "::" too
                    i++;
                }
                else
                    yield return part.Name;
            }
        }
    }

    /// <summary>
    /// Gets the Namespace for this <see cref="TypeName"/>, if any, optionally
    /// excluding the Global Namespace
    /// </summary>
    /// <param name="omitGlobalNamespace">
    /// Specifies whether to exclude the Global Namespace
    /// </param>
    /// <returns>
    /// A <see cref="string"/> representation of the Namespace of this
    /// <see cref="TypeName"/>
    /// </returns>
    public string? GetNamespaceName(bool omitGlobalNamespace = false)
    {
        if (!HasNamespace)
            return null;

        var ns = _nameParts[GetNamespaceNameRange(omitGlobalNamespace)];

        if (ns.IsDefaultOrEmpty)
            return null;

        return string.Concat(ns);
    }

    /// <summary>
    /// Creates an Array <see cref="TypeName"/> using this <see cref="TypeName"/>
    /// as the Element
    /// </summary>
    /// <param name="dimensions">
    /// Specifies the number of dimensions in the Array
    /// </param>
    /// <returns>
    /// A new <see cref="TypeName"/> which represents an Array of the Type
    /// of this <see cref="TypeName"/>
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// If the specified number of <paramref name="dimensions"/> is invalid
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// If the current <see cref="TypeName"/> is already for an Array Type
    /// </exception>
    public TypeName MakeArrayTypeName(int dimensions = 1)
    {
        if (dimensions <= 0 || dimensions >= 32)
            throw new ArgumentOutOfRangeException();
        if (IsArray)
            throw new InvalidOperationException();

        List<TypeNamePart> newNameParts =
        [
            .. _nameParts,
            new(SymbolDisplayPartKind.Punctuation, "[")
        ];
        for (int i = 1; i < dimensions; i++)
        {
            newNameParts.Add(new(SymbolDisplayPartKind.Punctuation, ","));
        }
        newNameParts.Add(new(SymbolDisplayPartKind.Punctuation, "]"));

        return new(newNameParts.ToImmutableArray(), _namespaceNameRange, "", SpecialType.None, TypeKind.Array)
        {
            Rank = dimensions,
            ElementTypeName = this
        };
    }

    /// <summary>
    /// Creates a Generic <see cref="TypeName"/> using the given <paramref name="genericArguments"/>
    /// </summary>
    /// <param name="genericArguments">
    /// Specifies one or more <see cref="TypeName"/>s to use as Generic
    /// arguments
    /// </param>
    /// <returns>
    /// A new <see cref="TypeName"/> which represents the current Generic Type with the
    /// specified <paramref name="genericArguments"/>
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// If this <see cref="TypeName"/> is not Generic or doesn't have an <see cref="OriginalDefinition"/>
    /// </exception>
    /// <exception cref="ArgumentException">
    /// If the number of arguments specified does not equal the number required
    /// </exception>
    public TypeName MakeGenericTypeName(params IReadOnlyList<TypeName> genericArguments)
    {
        if (!IsGeneric)
            throw new InvalidOperationException();

        TypeName genericDefinition = IsGenericDefinition
            ? this
            : OriginalDefinition ?? throw new InvalidOperationException();

        var argIdx = 0;
        var newNameParts = genericDefinition
            ._nameParts
            .SelectMany(p =>
            {
                if (p.Kind == SymbolDisplayPartKind.TypeParameterName)
                {
                    if (argIdx >= genericArguments.Count)
                        WrongNumberOfArgumentsSpecified();

                    return genericArguments[argIdx++]._nameParts;
                }
                return [p];
            })
            .ToImmutableArray();

        if (argIdx != genericArguments.Count)
            WrongNumberOfArgumentsSpecified();

        return new TypeName(newNameParts, genericDefinition._namespaceNameRange, genericDefinition.Name, SpecialType.None, genericDefinition.TypeKind, genericArguments)
        {
            ContainingType = genericDefinition.ContainingType,
            OriginalDefinition = genericDefinition,
            NullableAnnotation = genericDefinition.NullableAnnotation
        };

        [DoesNotReturn]
        static void WrongNumberOfArgumentsSpecified()
        {
            throw new ArgumentException("The wrong number of generic arguments were specified", nameof(genericArguments));
        }
    }

    public TypeName MakeNullable(bool isNullable)
    {
        if (IsValueType)
        {
            var currentNullability = OriginalDefinition?.SpecialType == SpecialType.System_Nullable_T;
            if (currentNullability == isNullable)
                return this;

            if (currentNullability)
                return GenericArguments[0];

            return NullableT.MakeGenericTypeName(this);
        }

        var newNullability = isNullable
            ? NullableAnnotation.Annotated
            : NullableAnnotation.NotAnnotated;

        if (NullableAnnotation == newNullability)
            return this;

        if (!isNullable)
        {
            return new(_nameParts[..^1], _namespaceNameRange, Name, SpecialType, TypeKind, GenericArguments)
            {
                ContainingType = ContainingType,
                OriginalDefinition = OriginalDefinition,
                NullableAnnotation = NullableAnnotation.NotAnnotated,
                Rank = IsArray ? Rank : default,
                ElementTypeName = ElementTypeName
            };
        }
        var newNameParts = new TypeNamePart[_nameParts.Count + 1];
        _nameParts.CopyTo(newNameParts);
        newNameParts[^1] = new(SymbolDisplayPartKind.Punctuation, "?");

        return new(ImmutableCollectionsMarshal.AsImmutableArray(newNameParts), _namespaceNameRange, Name, SpecialType, TypeKind, GenericArguments)
        {
            ContainingType = ContainingType,
            OriginalDefinition = OriginalDefinition,
            NullableAnnotation = NullableAnnotation.Annotated,
            Rank = IsArray ? Rank : default,
            ElementTypeName = ElementTypeName
        };
    }

    internal int GetNamePartCount() => _nameParts.Count;

    internal ref readonly TypeNamePart GetNamePart(int partIndex) => ref _nameParts.ItemRef(partIndex);

    internal Range GetNamespaceNameRange(bool omitGlobalNamespace)
    {
        if (!omitGlobalNamespace)
            return _namespaceNameRange;

        var (start, count) = _namespaceNameRange.GetOffsetAndLength(_nameParts.Count);

        if (count == 0 || !_nameParts[start].IsGlobalNamespace)
            return _namespaceNameRange;

        return new(start + 2, count);
    }

    internal Range GetTypeNameRange()
    {
        if (!HasNamespace)
            return new(0, _nameParts.Count);

        var namespaceEnd = _namespaceNameRange.End.GetOffset(_nameParts.Count);
        if (_nameParts[namespaceEnd] is { Kind: SymbolDisplayPartKind.Punctuation, Name: "." })
            namespaceEnd++;

        return new(namespaceEnd, _nameParts.Count);
    }

    public override string ToString() => GetFullName();

    public string? ToString(string? format, IFormatProvider? formatProvider)
    {
        return format switch
        {
            null => GetFullName(),
            "n" => GetNamespaceName(true),
            "N" => GetNamespaceName(),
            "t" => GetTypeNameOnly(true),
            "T" => GetTypeNameOnly(),
            "f" => GetFullName(true),
            "F" => GetFullName(),
            _ => throw new FormatException()
        };
    }

    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(TypeKind);
        hashCode.Add(SpecialType);

        foreach (var part in _nameParts)
        {
            hashCode.Add(part);
        }
        return hashCode.ToHashCode();
    }

    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is TypeName other)
            return Equals(other);

        return false;
    }

    public bool Equals([NotNullWhen(true)] TypeName? other)
    {
        return _nameParts.SequenceEqual(other?._nameParts);
    }

    public bool Equals([NotNullWhen(true)] TypeName? other, bool ignoreNullability)
    {
        if (!ignoreNullability)
            return Equals(other);

        if (other is null)
            return false;

        // Special Type's being the same is the be-all and end-all
        if (SpecialType != SpecialType.None && SpecialType == other.SpecialType)
            return true;

        if (TypeKind != other.TypeKind)
            return false;

        if (Arity != other.Arity)
            return false;

        if (HasNamespace != other.HasNamespace)
            return false;

        if (HasNamespace && !_nameParts[_namespaceNameRange].SequenceEqual(other._nameParts[_namespaceNameRange]))
            return false;

        if (Name != other.Name)
            return false;

        if (ContainingType is not null)
        {
            if (!ContainingType.Equals(other.ContainingType, ignoreNullability))
                return false;
        }
        else if (other.ContainingType is not null)
            return false;

        if (Arity > 0)
        {
            // Give the JIT a hint that it can drop bounds checks (these should be == Arity)
            System.Diagnostics.Debug.Assert(GenericArguments.Length == other.GenericArguments.Length);

            for (int i = 0; i < GenericArguments.Length; i++)
            {
                var generic = GenericArguments[i];
                var otherGeneric = other.GenericArguments[i];

                if (!generic.Equals(otherGeneric))
                    return false;
            }

            if (OriginalDefinition is not null)
            {
                if (!OriginalDefinition.Equals(other.OriginalDefinition, ignoreNullability))
                    return false;
            }
            else if (other.OriginalDefinition is not null)
                return false;
        }
        if (IsArray)
        {
            // TypeKind was identical so both must be Arrays

            if (Rank != other.Rank)
                return false;

            if (!ElementTypeName.Equals(other.ElementTypeName))
                return false;
        }
        return true;
    }

    public bool Equals([NotNullWhen(true)] ITypeSymbol? typeSymbol)
    {
        return Equals(typeSymbol, false);
    }

    public bool Equals([NotNullWhen(true)] ITypeSymbol? typeSymbol, bool ignoreNullability)
    {
        if (typeSymbol is null)
            return false;

        if (!ignoreNullability && !NullableAnnotationEqual(NullableAnnotation, typeSymbol.NullableAnnotation))
            return false;

        if (SpecialType != SpecialType.None && SpecialType == typeSymbol.SpecialType)
            return true;

        if (TypeKind != typeSymbol.TypeKind)
            return false;

        if (TypeKind != TypeKind.TypeParameter)
        {
            if (HasNamespace != typeSymbol.ContainingNamespace is not null)
                return false;

            if (HasNamespace)
            {
                var namespaceName = _nameParts[_namespaceNameRange];
                var otherNamespace = typeSymbol.ContainingNamespace;

                while (otherNamespace is not null)
                {
                    if (namespaceName.IsDefaultOrEmpty)
                    {
                        if (otherNamespace.IsGlobalNamespace)
                            break;

                        return false;
                    }
                    var namespaceNamePart = namespaceName[^1];

                    if (namespaceNamePart.Kind == SymbolDisplayPartKind.NamespaceName && otherNamespace.IsGlobalNamespace)
                        return false;
                    if (namespaceNamePart.IsGlobalNamespace && !otherNamespace.IsGlobalNamespace)
                        return false;

                    // The Global Namespace has the name "", so we can't directly compare them
                    if (!otherNamespace.IsGlobalNamespace && namespaceNamePart.Name != otherNamespace.Name)
                        return false;

                    namespaceName = namespaceName.SubSegmentOrDefault(0, namespaceName.Count - 2);
                    otherNamespace = otherNamespace.ContainingNamespace;
                }
                if (!namespaceName.IsDefaultOrEmpty)
                    return false;
            }

            if (ContainingType is not null)
            {
                if (!ContainingType.Equals(typeSymbol.ContainingType, ignoreNullability))
                    return false;
            }
            else if (ContainingType is not null)
                return false;
        }
        if (Name != typeSymbol.Name)
            return false;

        if (typeSymbol is INamedTypeSymbol { Arity: > 0 } genericTypeSymbol)
        {
            if (Arity != genericTypeSymbol.Arity)
                return false;

            // Give the JIT a hint that it can drop bounds checks (these should be == Arity)
            System.Diagnostics.Debug.Assert(GenericArguments.Length == genericTypeSymbol.TypeArguments.Length);

            for (int i = 0; i < GenericArguments.Length; i++)
            {
                var generic = GenericArguments[i];
                var otherGeneric = genericTypeSymbol.TypeArguments[i];

                if (!generic.Equals(otherGeneric, ignoreNullability))
                    return false;
            }
            if (OriginalDefinition is not null)
            {
                if (!OriginalDefinition.Equals(genericTypeSymbol.OriginalDefinition, ignoreNullability))
                    return false;
            }
            else if (!ReferenceEquals(genericTypeSymbol.OriginalDefinition, genericTypeSymbol))
                return false;
        }
        else if (Arity > 0)
            return false;

        if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
        {
            if (!IsArray)
                return false;

            if (Rank != arrayTypeSymbol.Rank)
                return false;

            if (!ElementTypeName.Equals(arrayTypeSymbol.ElementType, ignoreNullability))
                return false;
        }
        else if (IsArray)
            return false;

        return true;
    }

    private static bool NullableAnnotationEqual(NullableAnnotation left, NullableAnnotation right) => left switch
    {
        NullableAnnotation.Annotated => right == NullableAnnotation.Annotated,
        _ => right is not NullableAnnotation.Annotated
    };

    public static bool operator ==(TypeName? left, TypeName? right)
    {
        if (left is null)
            return right is null;

        return left.Equals(right);
    }

    public static bool operator !=(TypeName? left, TypeName? right) => !(left == right);

    internal static TypeName Parse(ITypeSymbol typeSymbol, bool omitGlobalNamespace = true) => Parse(typeSymbol, NullableContextOptions.Enable, omitGlobalNamespace);

    internal static TypeName Parse(ITypeSymbol typeSymbol, NullableContextOptions nullableContext, bool omitGlobalNamespace = false)
    {
        var displayFormat = SymbolDisplayFormat
            .FullyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.ExpandNullable);

        if ((nullableContext & NullableContextOptions.Annotations) != 0)
        {
            displayFormat = displayFormat
                .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        }
        if (omitGlobalNamespace)
        {
            displayFormat = displayFormat
                .WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted);
        }
        var displayParts = typeSymbol.ToDisplayParts(displayFormat);
        var typeNameParts = new TypeNamePart[displayParts.Length];

        // Don't use ImmutableArray.Create here as it will create a copy of the array passed to it
        // which is an un-necessary allocation/copy operation and will also stop us from being able
        // to share the underlying array between interconnected TypeName instances
        return BuildFromDisplayParts(displayParts, ImmutableCollectionsMarshal.AsImmutableArray(typeNameParts));

        TypeName BuildFromDisplayParts(ImmutableArraySegment<SymbolDisplayPart> displayParts, ImmutableArraySegment<TypeNamePart> typeNameParts, bool isGenericParamOrArg = false)
        {
            ITypeSymbol? typeSymbol = null;
            var tokenKind = NameTokenKind.None;
            int nsEnd = 0, arrayRank = 0, trimStart = 0;
            List<TypeName>? genericParamsOrArgs = null;
            TypeName? containingTypeName = null;
            TypeName? elementTypeName = null;
            NullableAnnotation typeNullable = NullableAnnotation.NotAnnotated;

            // Normally this would be done with a regular Array(Segment) followed by a
            // .ToImmutableArray() but that would cause extra allocations and copy ops,
            // which I don't want as TypeName is designed to be as lightweight as possible
            var writableNameParts = AsSpan(typeNameParts);

            for (int i = 0; i < displayParts.Count; i++)
            {
                var part = displayParts[i];
                var namePart = new TypeNamePart(part.Kind, part.ToString());
                writableNameParts[i] = namePart;

                switch (part.Kind)
                {
                    case SymbolDisplayPartKind.Space:
                        if (tokenKind == NameTokenKind.None)
                            trimStart++;
                        break;
                    case SymbolDisplayPartKind.Keyword when namePart.IsGlobalNamespace:
                    case SymbolDisplayPartKind.Punctuation when namePart.Name is "::" or ".":
                    case SymbolDisplayPartKind.NamespaceName:
                        if (tokenKind is NameTokenKind.None or NameTokenKind.NamespaceName)
                        {
                            tokenKind = NameTokenKind.NamespaceName;
                            nsEnd++;
                        }
                        break;
                    case SymbolDisplayPartKind.ClassName:
                    case SymbolDisplayPartKind.DelegateName:
                    case SymbolDisplayPartKind.EnumName:
                    case SymbolDisplayPartKind.InterfaceName:
                    case SymbolDisplayPartKind.RecordClassName:
                    case SymbolDisplayPartKind.RecordStructName:
                    case SymbolDisplayPartKind.StructName:
                        switch (tokenKind)
                        {
                            case NameTokenKind.None:
                            case NameTokenKind.NamespaceName:
                                // Drop the last '.' from the namespace name
                                if (nsEnd > 0 && typeNameParts[i - 1] is { Kind: SymbolDisplayPartKind.Punctuation, Name: "." })
                                    nsEnd--;

                                tokenKind = NameTokenKind.TypeName;
                                typeSymbol = part.Symbol as ITypeSymbol;
                                break;
                            case NameTokenKind.TypeName:
                                containingTypeName = BuildResult(typeNameParts[0..(i - 1)]);
                                typeSymbol = part.Symbol as ITypeSymbol;
                                genericParamsOrArgs = null;
                                arrayRank = 0;
                                elementTypeName = null;
                                break;
                        }
                        break;
                    case SymbolDisplayPartKind.Keyword when part.Symbol is ITypeSymbol inbuiltType:
                        tokenKind = NameTokenKind.TypeName;
                        typeSymbol ??= inbuiltType;
                        break;
                    case SymbolDisplayPartKind.TypeParameterName when part.Symbol is ITypeParameterSymbol typeParamSymbol:
                        tokenKind = NameTokenKind.TypeName;
                        typeSymbol ??= typeParamSymbol;
                        break;
                    case SymbolDisplayPartKind.Punctuation:
                        switch (namePart.Name)
                        {
                            case "<" when tokenKind == NameTokenKind.TypeName:
                            case "," when tokenKind == NameTokenKind.GenericDefinition:
                                tokenKind = NameTokenKind.GenericDefinition;
                                var genericArgTypeName = BuildFromDisplayParts(displayParts[(i + 1)..], typeNameParts[(i + 1)..], true);
                                (genericParamsOrArgs ??= []).Add(genericArgTypeName);

                                i = genericArgTypeName._nameParts.Offset + genericArgTypeName._nameParts.Count - 1;
                                break;
                            case ">" or "," when tokenKind == NameTokenKind.TypeName && isGenericParamOrArg && typeSymbol is not null:
                                return BuildResult(typeNameParts[0..i]);
                            case ">" when tokenKind == NameTokenKind.GenericDefinition:
                                tokenKind = NameTokenKind.TypeName;
                                break;
                            case "[":
                                if (tokenKind == NameTokenKind.TypeName)
                                {
                                    tokenKind = NameTokenKind.ArraySpecifier;
                                    elementTypeName = BuildResult(typeNameParts[0..i]);
                                    typeSymbol = null;
                                    typeNullable = NullableAnnotation.NotAnnotated;
                                    arrayRank = 0;
                                }
                                break;
                            case "," or "]" when tokenKind == NameTokenKind.ArraySpecifier:
                                arrayRank++;
                                break;
                            case "?":
                                typeNullable = NullableAnnotation.Annotated;
                                break;
                        }
                        break;
                    case SymbolDisplayPartKind.ErrorTypeName:
                        throw new InvalidOperationException("Cannot parse an Unknown Type Name");
                }
            }
            return BuildResult(typeNameParts);

            TypeName BuildResult(ImmutableArraySegment<TypeNamePart> typeNameParts)
            {
                TypeName? genericDefinition = null;
                int trimEnd = 0;

                switch (typeSymbol)
                {
                    // ISymbol.ToDisplayParts doesn't include an ITypeSymbol for the array,
                    // only the element type, so we have to use alternate means to handle it
                    case null when arrayRank > 0:
                        return new(typeNameParts.SubSegment(trimStart, typeNameParts.Count - trimEnd), new(0, nsEnd), string.Empty, SpecialType.None, TypeKind.Array)
                        {
                            NullableAnnotation = typeNullable,
                            Rank = arrayRank,
                            ElementTypeName = elementTypeName
                        };
                    case null:
                        throw new ArgumentException("Cannot Parse the specified Type Symbol", nameof(typeSymbol));

                    // Generic Definitions have an OriginalDefinition which is themselves,
                    // which we don't want to follow
                    case INamedTypeSymbol { Arity: > 0 } genericType when !ReferenceEquals(genericType, genericType.OriginalDefinition):
                        genericDefinition = Parse(genericType.OriginalDefinition, nullableContext, omitGlobalNamespace);
                        break;
                }
                var rtn = new TypeName(typeNameParts.SubSegment(trimStart, typeNameParts.Count - trimStart - trimEnd), new(0, nsEnd), typeSymbol.Name, typeSymbol.SpecialType, typeSymbol.TypeKind, genericParamsOrArgs)
                {
                    ContainingType = containingTypeName,
                    OriginalDefinition = genericDefinition,
                    NullableAnnotation = typeNullable,
                    Rank = arrayRank,
                    ElementTypeName = elementTypeName
                };
                return rtn;
            }

            static Span<TypeNamePart> AsSpan(ImmutableArraySegment<TypeNamePart> segment)
            {
                var source = segment.Array;

                var array = ImmutableCollectionsMarshal.AsArray(source);

                return array.AsSpan(segment.Offset, segment.Count);
            }
        }
    }

    internal static TypeName CreateSimple(string nameOnly, TypeKind typeKind, SpecialType specialType)
    {
        return new(ImmutableArray.Create(GetTypeName(nameOnly, typeKind)), default, nameOnly, specialType, typeKind);
    }

    internal static TypeName CreateSimple(string namespaceName, string name, TypeKind typeKind, SpecialType specialType)
    {
        var typeName = GetTypeName(name, typeKind);
        var namespaceParts = namespaceName.Split('.');
        var nameParts = ImmutableArray.CreateBuilder<TypeNamePart>(namespaceParts.Length * 2 + 1);
        for (int i = 0; i < namespaceParts.Length; i++)
        {
            var part = namespaceParts[i];

            if (part.StartsWith("global::"))
            {
                if (i != 0)
                    throw new ArgumentException("The namespace is malformed", nameof(namespaceName));

                part = part[8..];
                nameParts.AddRange(TypeNamePart.GlobalNamespace);
            }
            nameParts.Add(new(SymbolDisplayPartKind.NamespaceName, part));
            nameParts.Add(TypeNamePart.Dot);
        }
        var nsEnd = nameParts.Count - 1;

        nameParts.Add(typeName);

        return new TypeName(nameParts.ToImmutable(), new(0, nsEnd), name, specialType, typeKind);
    }

    private static TypeNamePart GetTypeName(string name, TypeKind typeKind)
    {
        if (name.IndexOfAny(['<', '.']) != -1)
            throw new ArgumentException("Only simple Type Names can be built using this method");

        return new(typeKind switch
        {
            TypeKind.Class => SymbolDisplayPartKind.ClassName,
            TypeKind.Enum => SymbolDisplayPartKind.EnumName,
            TypeKind.Struct => SymbolDisplayPartKind.StructName,
            _ => throw new ArgumentException("Only simple Type Names can be built using this method")
        }, name);
    }

    private enum NameTokenKind
    {
        None,
        NamespaceName,
        TypeName,
        GenericDefinition,
        ArraySpecifier,
    }
}

internal readonly record struct TypeNamePart(SymbolDisplayPartKind Kind, string Name)
{
    private const string GlobalNamespaceName = "global";

    internal static readonly TypeNamePart GenericTypeParameterT = new(SymbolDisplayPartKind.TypeParameterName, "T");
    internal static readonly TypeNamePart Dot = new(SymbolDisplayPartKind.Punctuation, ".");
    internal static readonly TypeNamePart GenericStart = new(SymbolDisplayPartKind.Punctuation, "<");
    internal static readonly TypeNamePart GenericEnd = new(SymbolDisplayPartKind.Punctuation, ">");
    internal static readonly TypeNamePart Comma = new(SymbolDisplayPartKind.Punctuation, ",");
    internal static readonly ImmutableArray<TypeNamePart> GlobalNamespace =
    [
        new(SymbolDisplayPartKind.Keyword, GlobalNamespaceName),
        new(SymbolDisplayPartKind.Punctuation, "::")
    ];
    internal static readonly TypeNamePart SystemNamespace = new(SymbolDisplayPartKind.NamespaceName, "System");
    internal static readonly ImmutableArray<TypeNamePart> NullableT =
    [
        ..GlobalNamespace,
        SystemNamespace,
        Dot,
        new(SymbolDisplayPartKind.StructName, "Nullable"),
        GenericStart,
        GenericTypeParameterT,
        GenericEnd
    ];

    public bool IsGlobalNamespace => Kind == SymbolDisplayPartKind.Keyword && Name == GlobalNamespaceName;

    public override string ToString() => Name;
}
