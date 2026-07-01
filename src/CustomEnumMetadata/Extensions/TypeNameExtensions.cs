using Dahonoss.CustomEnumMetadata.Infrastructure;
using System.Buffers;

namespace Dahonoss.CustomEnumMetadata.Extensions;

internal static class TypeNameExtensions
{
    extension (TypeName typeName)
    {
        public string GetSafeTypeName(string? prefix = null, string? suffix = null)
        {
            var typeNameRange = typeName.GetTypeNameRange();

            int maxResultLength = typeName.CalculateTotalLength(typeNameRange, out var start, out var end) + (prefix?.Length ?? 0) + (suffix?.Length ?? 0);
            char[]? rentedBuffer = maxResultLength < 256 ? null : ArrayPool<char>.Shared.Rent(maxResultLength);
            Span<char> buffer = rentedBuffer ?? stackalloc char[maxResultLength];
            try
            {
                Span<char> offsetBuffer = buffer;

                if (prefix is not null)
                {
                    prefix.AsSpan().CopyTo(offsetBuffer);
                    offsetBuffer = buffer[prefix.Length..];
                }
                for (int i = start; i < end; i++)
                {
                    ref readonly var namePart = ref typeName.GetNamePart(i);

                    if (namePart.IsGlobalNamespace)
                    {
                        // Skip the '::' that follows the global namespace too
                        i++;
                        continue;
                    }
                    switch (namePart)
                    {
                        case { Kind: Microsoft.CodeAnalysis.SymbolDisplayPartKind.Punctuation, Name: "." }:
                        case { Kind: Microsoft.CodeAnalysis.SymbolDisplayPartKind.Space }:
                            offsetBuffer[0] = '_';
                            offsetBuffer = offsetBuffer[1..];
                            continue;
                        case { Kind: Microsoft.CodeAnalysis.SymbolDisplayPartKind.Punctuation, Name: "<" }:
                            "Of".AsSpan().CopyTo(offsetBuffer);
                            offsetBuffer = offsetBuffer[2..];
                            maxResultLength++;
                            continue;
                        case { Kind: Microsoft.CodeAnalysis.SymbolDisplayPartKind.Punctuation }:
                            maxResultLength--;
                            continue;
                    }
                    namePart.Name.AsSpan().CopyTo(offsetBuffer);
                    offsetBuffer = offsetBuffer[namePart.Name.Length..];
                }
                suffix?.AsSpan().CopyTo(offsetBuffer);

                return buffer[..maxResultLength].ToString();
            }
            finally
            {
                if (rentedBuffer is not null)
                    ArrayPool<char>.Shared.Return(rentedBuffer);
            }
        }

        internal IEnumerable<TypeName> GetAllGenericTypeParameters()
        {
            // Use a stack to buffer as it will allow us to correct the order
            var rtn = new Stack<TypeName>();

            AddTypeParameters(typeName);
            while (typeName.ContainingType is not null)
            {
                AddTypeParameters(typeName.ContainingType);
                typeName = typeName.ContainingType;
            }
            return rtn;

            void AddTypeParameters(TypeName typeName)
            {
                if (typeName.IsGeneric && typeName.Arity > 0)
                {
                    var typeParams = typeName.GenericArguments;

                    // Need to do this in reverse order
                    for (int i = typeParams.Length - 1; i >= 0; i--)
                    {
                        rtn.Push(typeParams[i]);
                    }
                }
            }
        }
        private int CalculateTotalLength(Range namePartRange, out int start, out int end)
        {
            int total = 0;
            var (offset, length) = namePartRange.GetOffsetAndLength(typeName.GetNamePartCount());
            start = offset;
            end = offset + length;

            for (int i = start; i < end; i++)
            {
                ref readonly var namePart = ref typeName.GetNamePart(i);

                total += namePart.Name.Length;
            }
            return total;
        }
    }
}
