using Dahonoss.CustomEnumMetadata.Infrastructure;
using Microsoft.CodeAnalysis;
using System.Buffers;
using System.CodeDom.Compiler;
using System.Collections.Immutable;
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

    private static ConditionalWeakTable<IndentedTextWriter, HashSet<string>> s_inScopeNamespaces = new();

    extension(IndentedTextWriter codeWriter)
    {
        internal IndentedBlock WriteBlock(bool includeTrailingSemicolon = false, bool includeEndingNewLine = true)
        {
            return new(codeWriter, '{', '}', includeTrailingSemicolon, includeEndingNewLine);
        }

        internal IndentedBlock WriteBlock(char openingSymbol, char closingSymbol, bool includeTrailingSemicolon, bool includeEndingNewLine = false)
        {
            return new(codeWriter, openingSymbol, closingSymbol, includeTrailingSemicolon, includeEndingNewLine);
        }

        internal IndentedBlock IndentBlock()
        {
            return new(codeWriter, null, null, false);
        }

        internal void WriteLines(params string[] lines)
        {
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
                        var line = textSpan.Slice(0, newlinePos).TrimEnd('\r');
                        textSpan = newlinePos + 1 > textSpan.Length
                            ? []
                            : textSpan.Slice(newlinePos + 1);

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

        internal void WritePreformattedLine(string preformattedText)
        {
            codeWriter.WritePreformatted(preformattedText);
            codeWriter.WriteLine();
        }

        internal void WriteTypeName(TypeName typeName, string format)
        {
            switch (format)
            {
                case "n":
                    codeWriter.Write(typeName.GetNamespaceName(true));
                    break;
                case "N":
                    codeWriter.Write(typeName.GetNamespaceName());
                    break;
                case "t":
                case "T":
                    codeWriter.WriteTypeNameParts(typeName, null, NamespaceKind.None);
                    break;
                case "f":
                    codeWriter.WriteTypeName(typeName, true);
                    break;
                case "F":
                    codeWriter.WriteTypeName(typeName);
                    break;
                default:
                    throw new FormatException();
            }
        }

        internal void WriteTypeName(TypeName typeName, bool omitGlobalNamespace = false)
        {
            if (!s_inScopeNamespaces.TryGetValue(codeWriter, out var inScopeNamespaces))
            {
                codeWriter.Write(typeName.ToString());
                return;
            }

            codeWriter.WriteTypeNameParts(typeName, inScopeNamespaces, omitGlobalNamespace ? NamespaceKind.OmitGlobal : NamespaceKind.Default);
        }

        private void WriteTypeNameParts(TypeName typeName, HashSet<string>? inScopeNamespaces, NamespaceKind namespaceKind)
        {
            if (namespaceKind != NamespaceKind.None)
            {
                var nsName = typeName.GetNamespaceName(namespaceKind == NamespaceKind.OmitGlobal);

                if (nsName is not null && inScopeNamespaces?.Contains(nsName) is false)
                {
                    codeWriter.Write(nsName);
                    codeWriter.Write('.');
                }
            }
            var typeNameRange = typeName.GetTypeNameRange();

            if (typeName.ContainingType is not null)
            {
                codeWriter.WriteTypeNameParts(typeName.ContainingType, inScopeNamespaces, NamespaceKind.None);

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
                        codeWriter.WriteTypeNameParts(genericArgTypeName, inScopeNamespaces, namespaceKind);
                        i += genericArgTypeName.GetNamePartCount();
                        break;
                    case { Kind: SymbolDisplayPartKind.Punctuation, Name: "," } when argIdx >= 0:
                        argIdx++;
                        codeWriter.Write(namePart.Name);
                        codeWriter.Write(' ');
                        genericArgTypeName = typeName.GenericArguments[argIdx];
                        codeWriter.WriteTypeNameParts(genericArgTypeName, inScopeNamespaces, namespaceKind);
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
        }

        internal void SetGlobalNamespaces(ImmutableArray<string> globalNamespaces)
        {
            _ = s_inScopeNamespaces.GetValue(codeWriter, _ => [.. globalNamespaces]);
        }

        internal void ImportNamespace(string namespaceName)
        {
            var inScopeNamespaces = s_inScopeNamespaces.GetOrCreateValue(codeWriter);
            if (inScopeNamespaces.Add(namespaceName))
                codeWriter.WritePreformattedLine($"using {namespaceName};");
        }

        internal void WriteNamespaceStatement(string namespaceName)
        {
            codeWriter.WritePreformattedLine($"namespace {namespaceName};");

            var inScopeNamespaces = s_inScopeNamespaces.GetOrCreateValue(codeWriter);
            inScopeNamespaces.Add(namespaceName);

            int nsDelimiter = namespaceName.LastIndexOf('.');
            while (nsDelimiter >= 0)
            {
                namespaceName = namespaceName[0..nsDelimiter];
                inScopeNamespaces.Add(namespaceName);

                nsDelimiter = namespaceName.LastIndexOf('.');
            }
        }
    }

    private enum NamespaceKind { Default, OmitGlobal, None };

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
            codeWriter.Write(t?.ToString());
        }

        public void AppendFormatted<T>(T t, string format) where T : IFormattable
        {
            codeWriter.Write(format, t);
        }

        public void AppendFormatted<T>(T t, int alignment, string format) where T : IFormattable
        {
            var formatString = $"{alignment}:{format}";
            codeWriter.Write(formatString, t);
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

    internal static void WritePreformatted(this IndentedTextWriter codeWriter, [InterpolatedStringHandlerArgument(nameof(codeWriter))] LiteralCodeInterpolatedStringHandler preformattedCode)
    {
        // This has to be done as an old-school Extension Method, otherwise we can't
        // pass the receiver (IndentedTextWriter) to the handler...

        // All the work is actually done by the handler though, so this method is a no-op
    }

    internal static void WritePreformattedLine(this IndentedTextWriter codeWriter, [InterpolatedStringHandlerArgument(nameof(codeWriter))] LiteralCodeInterpolatedStringHandler preformattedCode)
    {
        // This has to be done as an old-school Extension Method, otherwise we can't
        // pass the receiver (IndentedTextWriter) to the handler...

        // All the work is actually done by the handler though, so this method is a no-op
        codeWriter.WriteLine();
    }
}