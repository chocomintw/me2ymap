// HashConverter.cs
using System;
using System.Globalization;

namespace YMapExporter
{
    public static class HashConverter
    {
        public static string ConvertToArchetypeName(string modelHash)
        {
            if (string.IsNullOrEmpty(modelHash))
                return "hash_00000000";

            // Remove any whitespace
            modelHash = modelHash.Trim();

            // Check if it's already in "hash_XXXXXXXX" format
            if (modelHash.StartsWith("hash_", StringComparison.OrdinalIgnoreCase))
            {
                // Validate it has proper format: hash_ + 8 hex chars
                if (modelHash.Length == 13 &&
                    uint.TryParse(modelHash.Substring(5), NumberStyles.HexNumber, null, out _))
                {
                    return modelHash;
                }
            }

            // Try to parse as hex with "0x" prefix (like "0xfc205949")
            if (modelHash.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                string hexPart = modelHash.Substring(2);
                if (uint.TryParse(hexPart, NumberStyles.HexNumber, null, out uint hexHash))
                {
                    return "hash_" + hexHash.ToString("X8");
                }
            }

            // Try to parse as decimal string (like "115244073")
            if (ulong.TryParse(modelHash, out ulong decimalHash))
            {
                return "hash_" + ((uint)decimalHash).ToString("X8");
            }

            // Try to parse as hex without prefix (like "fc205949")
            if (uint.TryParse(modelHash, NumberStyles.HexNumber, null, out uint directHexHash))
            {
                return "hash_" + directHexHash.ToString("X8");
            }

            // Default fallback
            return "hash_00000000";
        }

        public static string ConvertToArchetypeName(int modelHash)
        {
            return "hash_" + ((uint)modelHash).ToString("X8");
        }

        public static string ConvertToArchetypeName(uint modelHash)
        {
            return "hash_" + modelHash.ToString("X8");
        }

        public static string ConvertToArchetypeName(long modelHash)
        {
            return "hash_" + ((uint)modelHash).ToString("X8");
        }
    }
}