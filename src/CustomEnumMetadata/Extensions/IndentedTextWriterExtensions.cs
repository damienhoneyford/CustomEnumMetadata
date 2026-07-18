using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.Buffers;
using System.CodeDom.Compiler;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class IndentedTextWriterExtensions
{
    internal readonly struct IndentedBlock : IDisposable
    {
        private readonly IndentedTextWriter _codeWriter;
        private readonly string? _closingSymbol;
        private readonly bool _endingNewLine;

        internal IndentedBlock(IndentedTextWriter codeWriter, char? openingSymbol, char? closingSymbol, bool includeTrailingSemicolon, bool includeEndingNewLine = true)
        {
            _codeWriter = codeWriter;
            _closingSymbol = closingSymbol switch
            {
                null when !includeTrailingSemicolon => null,
                null => ";",
                var chr when !includeTrailingSemicolon => chr.ToString(),
                var chr => $"{chr};"
            };
            _endingNewLine = includeEndingNewLine;

            if (openingSymbol.HasValue)
            {
                codeWriter.Write(openingSymbol.Value);
                codeWriter.WriteLine();
            }
            codeWriter.Indent++;
        }

        public void Dispose()
        {
            _codeWriter.Indent--;
            if (_closingSymbol is not null)
            {
                _codeWriter.Write(_closingSymbol);
                if (_endingNewLine)
                    _codeWriter.WriteLine();
            }
        }
    }

    private static readonly ConditionalWeakTable<IndentedTextWriter, HashSet<string>> s_inScopeNamespaces = new();

    extension(IndentedTextWriter codeWriter)
    {
        /// <summary>
        /// Writes the start of a code block to the <see cref="IndentedTextWriter"/> and the
        /// end of it when the returned <see cref="IndentedBlock"/> is disposed
        /// </summary>
        /// <param name="includeTrailingSemicolon">
        /// Specifies whether a <c>;</c> should be written after the end of the code block
        /// </param>
        /// <param name="includeEndingNewLine">
        /// Specifies whether a new line should be written after the end of the code block
        /// and the trailing semicolon, if applicable
        /// </param>
        /// <returns>
        /// An <see cref="IDisposable"/> that will write the end of the block upon disposal
        /// </returns>
        internal IndentedBlock WriteBlock(bool includeTrailingSemicolon = false, bool includeEndingNewLine = true)
        {
            return new(codeWriter, '{', '}', includeTrailingSemicolon, includeEndingNewLine);
        }

        /// <summary>
        /// Writes teh start of a block to the <see cref="IndentedTextWriter"/> and the
        /// end of it when the returned <see cref="IndentedBlock"/> is disposed
        /// </summary>
        /// <param name="includeTrailingSemicolon">
        /// Specifies whether a <c>;</c> should be written after the end of the code block
        /// </param>
        /// <param name="includeEndingNewLine">
        /// Specifies whether a new line should be written after the end of the code block
        /// and the trailing semicolon, if applicable
        /// </param>
        /// <returns>
        /// An <see cref="IDisposable"/> that will write the end of the block upon disposal
        /// </returns>
        internal IndentedBlock WriteBlock(char openingSymbol, char closingSymbol, bool includeTrailingSemicolon, bool includeEndingNewLine = false)
        {
            return new(codeWriter, openingSymbol, closingSymbol, includeTrailingSemicolon, includeEndingNewLine);
        }

        /// <summary>
        /// Increases the <see cref="IndentedTextWriter.Indent"/> and will reduce it once
        /// the returned <see cref="IndentedBlock"/> is disposed
        /// </summary>
        /// <returns>
        /// An <see cref="IDisposable"/> that will reduce the indentation of the
        /// <see cref="IndentedTextWriter"/> upon disposal
        /// </returns>
        internal IndentedBlock IndentBlock()
        {
            return new(codeWriter, null, null, false);
        }

        /// <summary>
        /// Writes the given <paramref name="lines"/> to the <see cref="IndentedTextWriter"/>,
        /// indenting all bar the first line by one level
        /// </summary>
        /// <remarks>
        /// This method is guaranteed to restore the <see cref="IndentedTextWriter.Indent"/>
        /// to the same level as it was prior to calling the method
        /// </remarks>
        internal void WriteLines(params ReadOnlySpan<string> lines)
        {
            if (lines.IsEmpty)
                return;

            int originalIndent = codeWriter.Indent;
            try
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (i == 1)
                        codeWriter.Indent++;

                    codeWriter.WriteLine(lines[i]);
                }
            }
            finally
            {
                codeWriter.Indent = originalIndent;
            }
        }

        /// <summary>
        /// Writes a new line to the <see cref="IndentedTextWriter"/> without any indentation
        /// </summary>
        internal void WriteEmptyLine()
        {
            codeWriter.WriteLineNoTabs(string.Empty);
        }

        internal void WriteAsByte(byte value)
        {
            codeWriter.Write("(byte)");
            codeWriter.Write(value);
        }

        internal void WriteAsBool(bool value)
        {
            codeWriter.Write(value ? "true" : "false");
        }

        internal void WriteAsChar(char value)
        {
            codeWriter.Write('\'');
            codeWriter.Write(value);
            codeWriter.Write('\'');
        }

        internal void WriteAsDecimal(decimal value)
        {
            codeWriter.Write(value);
            codeWriter.Write('M');
        }

        internal void WriteAsDouble(double value)
        {
            codeWriter.Write(value);
            codeWriter.Write('D');
        }

        internal void WriteAsInt16(short value)
        {
            codeWriter.Write("(short)");
            codeWriter.Write(value);
        }

        internal void WriteAsInt32(int value)
        {
            codeWriter.Write(value);
        }

        internal void WriteAsInt64(long value)
        {
            codeWriter.Write(value);
            codeWriter.Write('L');
        }

        internal void WriteAsSByte(sbyte value)
        {
            codeWriter.Write("(sbyte)");
            codeWriter.Write(value);
        }

        internal void WriteAsSingle(float value)
        {
            codeWriter.Write(value);
            codeWriter.Write('F');
        }

        internal void WriteAsString(string value)
        {
            codeWriter.Write('"');
            codeWriter.Write(value);
            codeWriter.Write('"');
        }

        internal void WriteAsUInt16(ushort value)
        {
            codeWriter.Write("(ushort)");
            codeWriter.Write(value);
        }

        internal void WriteAsUInt32(uint value)
        {
            codeWriter.Write(value);
            codeWriter.Write('U');
        }

        internal void WriteAsUInt64(ulong value)
        {
            codeWriter.Write(value);
            codeWriter.Write("UL");
        }

        internal void WriteNull() => codeWriter.Write("null");

        /// <summary>
        /// Writes the pre-formatted text to the <see cref="IndentedTextWriter"/>
        /// </summary>
        /// <remarks>
        /// 🛈 This method ensures that indentation is correct if the <paramref name="preformattedText"/>
        /// spans multiple lines, but it does <b>not</b> normalize tabs
        /// </remarks>
        internal void WritePreformatted(string preformattedText)
        {
            var textSpan = preformattedText.AsSpan();
            var buffer = ArrayPool<char>.Shared.Rent(256);
            try
            {
                while (textSpan.Length > 0)
                {
                    var newlinePos = textSpan.IndexOf('\n');
                    if (newlinePos >= 0)
                    {
                        var line = textSpan[..newlinePos].TrimEnd('\r');
                        textSpan = newlinePos + 1 >= textSpan.Length
                            ? []
                            : textSpan[(newlinePos + 1)..];

                        if (line.Length <= buffer.Length)
                        {
                            line.CopyTo(buffer);
                            codeWriter.WriteLine(buffer, 0, line.Length);
                        }
                        else
                            codeWriter.WriteLine(line.ToString());
                    }
                    else
                    {
                        if (textSpan.Length <= buffer.Length)
                        {
                            textSpan.CopyTo(buffer);
                            codeWriter.Write(buffer, 0, textSpan.Length);
                        }
                        else
                            codeWriter.Write(textSpan.ToString());

                        break;
                    }
                }
            }
            finally
            {
                ArrayPool<char>.Shared.Return(buffer);
            }
        }

        /// <summary>
        /// Writes the pre-formatted text to the <see cref="IndentedTextWriter"/>,
        /// followed by a new line
        /// </summary>
        /// <remarks>
        /// 🛈 This method ensures that indentation is correct if the <paramref name="preformattedText"/>
        /// spans multiple lines, but it does <b>not</b> normalize tabs
        /// </remarks>
        internal void WritePreformattedLine(string preformattedText)
        {
            codeWriter.WritePreformatted(preformattedText);
            codeWriter.WriteLine();
        }

        /// <summary>
        /// Writes a <see cref="TypeName"/> to the <see cref="IndentedTextWriter"/>,
        /// formatted according to the given <paramref name="format"/> string
        /// </summary>
        /// <param name="typeName">
        /// Specifies the <see cref="TypeName"/> to write
        /// </param>
        /// <param name="format">
        /// Specifies how to format the <see cref="TypeName"/>, which should be one of the following:
        /// <list type="bullet">
        /// <item><c>n</c> - Namespace Only, excluding the Global namespace</item>
        /// <item><c>N</c> - Namespace Only, including the Global namespace</item>
        /// <item><c>t</c> - Type Name Only, including any Generic arguments (excluding Global namespace)/Array specification</item>
        /// <item><c>T</c> - Type Name Only, including any Generic arguments (including Global namespace)/Array specification</item>
        /// <item><c>f</c> - Fully Qualified, excluding the Global namespace</item>
        /// <item><c>F</c> - Fully Qualified, including the Global namespace</item>
        /// <item><c>m</c> - Minimally Qualified, excluding the Global namespace</item>
        /// <item><c>M</c> - Minimally Qualified, including the Global namespace</item>
        /// </list>
        /// </param>
        /// <exception cref="FormatException">
        /// If <paramref name="format"/> is not a recognised format string
        /// </exception>
        internal void WriteTypeName(TypeName typeName, string format)
        {
            switch (format)
            {
                case "n":
                    WriteNamespaceParts(true);
                    break;
                case "N":
                    WriteNamespaceParts(false);
                    break;
                case "t":
                    codeWriter.WriteTypeNameParts(typeName, null, NamespaceHandling.None, NamespaceHandling.OmitGlobal);
                    break;
                case "T":
                    codeWriter.WriteTypeNameParts(typeName, null, NamespaceHandling.None);
                    break;
                case "f":
                    codeWriter.Write(typeName.GetFullName(true));
                    break;
                case "F":
                    codeWriter.Write(typeName.GetFullName());
                    break;
                case "m":
                    codeWriter.WriteTypeName(typeName, true);
                    break;
                case "M":
                    codeWriter.WriteTypeName(typeName);
                    break;
                default:
                    throw new FormatException();
            }

            void WriteNamespaceParts(bool omitGlobalNamespace)
            {
                var (start, count) = typeName
                    .GetNamespaceNameRange(omitGlobalNamespace)
                    .GetOffsetAndLength(typeName.GetNamePartCount());

                for (int i = 0; i < count; i++)
                {
                    ref readonly var part = ref typeName.GetNamePart(start + i);

                    codeWriter.Write(part.Name);
                }
            }
        }

        /// <summary>
        /// Writes a minimally-qualified <see cref="TypeName"/> to the <see cref="IndentedTextWriter"/>
        /// </summary>
        /// <param name="typeName">
        /// Specifies the <see cref="TypeName"/> to write
        /// </param>
        /// <param name="omitGlobalNamespace">
        /// Specifies whether the Global namespace (<c>global::</c>) should be omitted
        /// </param>
        /// <remarks>
        /// The <see cref="TypeName"/> is reduced to its shortest form by using in-scope
        /// namespaces to qualify it instead
        /// </remarks>
        /// <see cref="ImportNamespace(IndentedTextWriter, string)"/>
        /// <see cref="WriteNamespaceStatement(IndentedTextWriter, string)"/>
        /// <see cref="SetGlobalNamespaces(IndentedTextWriter, ImmutableArray{string})"/>
        internal void WriteTypeName(TypeName typeName, bool omitGlobalNamespace = false)
        {
            if (typeName.OriginalDefinition?.SpecialType == SpecialType.System_Nullable_T && typeName.Arity == 1)
            {
                codeWriter.WriteTypeName(typeName.GenericArguments[0], omitGlobalNamespace);
                codeWriter.Write('?');
                return;
            }

            s_inScopeNamespaces.TryGetValue(codeWriter, out var inScopeNamespaces);
            var namespaceHandling = omitGlobalNamespace
                ? NamespaceHandling.OmitGlobal
                : NamespaceHandling.Default;

            codeWriter.WriteTypeNameParts(typeName, inScopeNamespaces, namespaceHandling, namespaceHandling);
        }

        /// <summary>
        /// Writes a <paramref name="typeName"/> to the <see cref="IndentedTextWriter"/>, omitting
        /// parts based on the specified <paramref name="namespaceHandling"/> and whether namespaces
        /// are in-scope within the <paramref name="inScopeNamespaces"/>
        /// </summary>
        /// <param name="typeName">
        /// Specifies the <see cref="TypeName"/> to write
        /// </param>
        /// <param name="inScopeNamespaces">
        /// Specifies the in-scope namespaces (if any)
        /// </param>
        /// <param name="namespaceHandling">
        /// Specifies how Namespaces should be treated
        /// </param>
        private void WriteTypeNameParts(TypeName typeName, HashSet<string>? inScopeNamespaces,
            NamespaceHandling namespaceHandling,
            NamespaceHandling embeddedNamespaceHandling = NamespaceHandling.Default)
        {
            if (TryGetQualifyingNamespace(out var namespaceName))
            {
                codeWriter.Write(namespaceName);
                codeWriter.Write('.');
            }
            var typeNameRange = typeName.GetTypeNameRange();

            if (typeName.ContainingType is not null)
            {
                codeWriter.WriteTypeNameParts(typeName.ContainingType, inScopeNamespaces, NamespaceHandling.None);

                typeNameRange = new(typeName.ContainingType.GetTypeNameRange().End.Value, typeNameRange.End);
            }
            var (start, count) = typeNameRange.GetOffsetAndLength(typeName.GetNamePartCount());
            var argIdx = -1;

            for (int i = 0; i < count; i++)
            {
                ref readonly var namePart = ref typeName.GetNamePart(start + i);

                switch (namePart)
                {
                    case { Kind: SymbolDisplayPartKind.Punctuation, Name: "<" } when argIdx == -1:
                        argIdx = 0;
                        codeWriter.Write(namePart.Name);
                        var genericArgTypeName = typeName.GenericArguments[argIdx];
                        codeWriter.WriteTypeNameParts(genericArgTypeName, inScopeNamespaces, embeddedNamespaceHandling);
                        i += genericArgTypeName.GetNamePartCount();
                        break;
                    case { Kind: SymbolDisplayPartKind.Punctuation, Name: "," } when argIdx >= 0:
                        argIdx++;
                        codeWriter.Write(namePart.Name);
                        codeWriter.Write(' ');
                        genericArgTypeName = typeName.GenericArguments[argIdx];
                        codeWriter.WriteTypeNameParts(genericArgTypeName, inScopeNamespaces, embeddedNamespaceHandling);
                        i += genericArgTypeName.GetNamePartCount() + 1;
                        break;
                    case { Kind: SymbolDisplayPartKind.Punctuation, Name: ">" } when argIdx >= 0:
                        argIdx = -1;
                        break;
                }
                if (argIdx == -1)
                {
                    codeWriter.Write(namePart.Name);
                }
            }

            bool TryGetQualifyingNamespace([NotNullWhen(true)] out string? namespaceName)
            {
                namespaceName = null;
                // No namespace if we've been asked to omit it
                if (namespaceHandling == NamespaceHandling.None)
                    return false;

                var nsName = typeName.GetNamespaceName(namespaceHandling == NamespaceHandling.OmitGlobal);

                // No namespace or doesn't need to be qualified as it's in-scope
                if (nsName is null || inScopeNamespaces?.Contains(StripGlobal(nsName)) is true)
                    return false;

                // Namespace is required to qualify the type
                namespaceName = nsName;
                return true;
            }
        }

        private static string StripGlobal(string namespaceName) => namespaceName.StartsWith("global::")
            ? namespaceName[8..]
            : namespaceName;

        /// <summary>
        /// Specifies an <see cref="ImmutableArray{T}"/> of namespaces which are
        /// globally available and should be added to the internal list of in-scope
        /// namespaces
        /// </summary>
        /// <param name="globalNamespaces">
        /// Specifies the global namespaces
        /// </param>
        internal void SetGlobalNamespaces(ImmutableArray<string> globalNamespaces)
        {
            _ = s_inScopeNamespaces.GetValue(codeWriter, _ => [.. globalNamespaces.Select(StripGlobal)]);
        }

        /// <summary>
        /// Writes a <c>using</c> keyword along with the given <paramref name="namespaceName"/>
        /// and adds it to the internal list of in-scope namespaces
        /// </summary>
        /// <param name="namespaceName">
        /// Specifies the namespace to import
        /// </param>
        /// <param name="alias">
        /// Specifies the optional alias for the namespace
        /// </param>
        internal void ImportNamespace(string namespaceName, string? alias = null)
        {
            var inScopeNamespaces = s_inScopeNamespaces.GetOrCreateValue(codeWriter);

            if (alias is not null)
            {
                if (inScopeNamespaces.Add(alias))
                    codeWriter.WritePreformattedLine($"using {alias} = {namespaceName};");
            }
            else if (inScopeNamespaces.Add(StripGlobal(namespaceName)))
                codeWriter.WritePreformattedLine($"using {namespaceName};");
        }

        /// <summary>
        /// Writes the <c>namespace</c> keyword along with the given <paramref name="namespaceName"/>
        /// and adds it to the internal list of in-scope namespaces
        /// </summary>
        /// <param name="namespaceName">
        /// Specifies the namespace name
        /// </param>
        internal void WriteNamespaceStatement(string namespaceName)
        {
            codeWriter.WritePreformattedLine($"namespace {namespaceName};");

            var inScopeNamespaces = s_inScopeNamespaces.GetOrCreateValue(codeWriter);
            inScopeNamespaces.Add(namespaceName = StripGlobal(namespaceName));

            // Add any parent namespace(s) to the list of in-scope namespaces
            // to allow any types in them to be minimally qualified
            int nsDelimiter = namespaceName.LastIndexOf('.');
            while (nsDelimiter >= 0)
            {
                namespaceName = namespaceName[0..nsDelimiter];
                inScopeNamespaces.Add(namespaceName);

                nsDelimiter = namespaceName.LastIndexOf('.');
            }
        }
    }

    /// <summary>
    /// Specifies how Namespaces should be treated when writing
    /// them to the <see cref="IndentedTextWriter"/>
    /// </summary>
    private enum NamespaceHandling
    {
        /// <summary>
        /// The Namespace should be written verbatim
        /// </summary>
        Default,
        /// <summary>
        /// The Global Namespace (if present) should be omitted
        /// </summary>
        OmitGlobal,
        /// <summary>
        /// The whole Namespace should be omitted
        /// </summary>
        None
    };

    /// <summary>
    /// Provides an Interpolated String Handler that writes directly to a <see cref="IndentedTextWriter"/>,
    /// reducing the amount allocations needed
    /// </summary>
    [InterpolatedStringHandler]
#pragma warning disable CS9113 // Parameter is unread.
    internal readonly ref struct LiteralCodeInterpolatedStringHandler(int literalLength, int formattedCount, IndentedTextWriter codeWriter)
#pragma warning restore CS9113 // Parameter is unread.
    {
        public void AppendLiteral(string s)
        {
            codeWriter.WritePreformatted(s);
        }

        public void AppendFormatted<T>(T t)
        {
            switch (t)
            {
                case bool b:
                    codeWriter.WriteAsBool(b);
                    break;
                case byte b:
                    codeWriter.WriteAsByte(b);
                    break;
                case short s:
                    codeWriter.WriteAsInt16(s);
                    break;
                case ushort us:
                    codeWriter.WriteAsUInt16(us);
                    break;
                case int i:
                    codeWriter.WriteAsInt32(i);
                    break;
                case uint ui:
                    codeWriter.WriteAsUInt32(ui);
                    break;
                case long l:
                    codeWriter.WriteAsInt64(l);
                    break;
                case ulong ul:
                    codeWriter.WriteAsUInt64(ul);
                    break;
                case float s:
                    codeWriter.WriteAsSingle(s);
                    break;
                case double d:
                    codeWriter.WriteAsDouble(d);
                    break;
                case decimal d:
                    codeWriter.WriteAsDecimal(d);
                    break;
                case sbyte sb:
                    codeWriter.WriteAsSByte(sb);
                    break;
                case char:
                case string:
                    // Don't do anything special with these
                default:
                    if (t is not null)
                        codeWriter.Write(t);
                    break;
            }
        }

        public void AppendFormatted<T>(T t, string format) where T : IFormattable
        {
            codeWriter.Write($"{{0:{format}}}", t);
        }

        public void AppendFormatted<T>(T t, int alignment, string format) where T : IFormattable
        {
            codeWriter.Write($"{{0,{alignment}:{format}}}", t);
        }

        public void AppendFormatted(IEnumerable<string> sequence)
        {
            foreach (var item in sequence)
            {
                codeWriter.Write(item);
            }
        }

        public void AppendFormatted(TypeName typeName)
        {
            codeWriter.WriteTypeName(typeName);
        }

        public void AppendFormatted(TypeName typeName, string format)
        {
            codeWriter.WriteTypeName(typeName, format);
        }

        public override string ToString() => string.Empty;
    }

    /// <summary>
    /// Writes pre-formatted text directly to the <see cref="IndentedTextWriter"/>
    /// </summary>
    /// <param name="codeWriter">
    /// Specifies the <see cref="IndentedTextWriter"/> to write to
    /// </param>
    /// <param name="preformattedCode">
    /// Specifies the pre-formatted text to write
    /// </param>
    /// <remarks>
    /// 🛈 This method ensures that indentation is correct if the <paramref name="preformattedText"/>
    /// spans multiple lines, but it does <b>not</b> normalize tabs
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Won't work otherwise")]
    internal static void WritePreformatted(this IndentedTextWriter codeWriter, [InterpolatedStringHandlerArgument(nameof(codeWriter))] LiteralCodeInterpolatedStringHandler preformattedCode)
    {
        // This has to be done as an old-school Extension Method, otherwise we can't
        // pass the receiver (IndentedTextWriter) to the handler...

        // All the work is actually done by the handler though, so this method is a no-op
    }

    /// <summary>
    /// Writes pre-formatted text directly to the <see cref="IndentedTextWriter"/>, followed by a new line.
    /// </summary>
    /// <param name="codeWriter">
    /// Specifies the <see cref="IndentedTextWriter"/> to write to
    /// </param>
    /// <param name="preformattedCode">
    /// Specifies the pre-formatted text to write
    /// </param>
    /// <remarks>
    /// 🛈 This method ensures that indentation is correct if the <paramref name="preformattedText"/>
    /// spans multiple lines, but it does <b>not</b> normalize tabs
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Won't work otherwise")]
    internal static void WritePreformattedLine(this IndentedTextWriter codeWriter, [InterpolatedStringHandlerArgument(nameof(codeWriter))] LiteralCodeInterpolatedStringHandler preformattedCode)
    {
        // This has to be done as an old-school Extension Method, otherwise we can't
        // pass the receiver (IndentedTextWriter) to the handler...

        // All the work is actually done by the handler though, so this method is a
        // no-op, other than...

        codeWriter.WriteLine();
    }
}