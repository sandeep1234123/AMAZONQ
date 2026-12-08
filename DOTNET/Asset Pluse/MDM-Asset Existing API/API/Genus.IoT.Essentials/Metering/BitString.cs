using System;
using System.Collections;
using System.Linq;

namespace Genus.IoT.Essentials.Metering
{
    public class BitString
    {
        private BitArray Elements { get; }
        public BitString(string hexString)
        {
            byte[] alertBytes = GetBytesFromHexString(hexString);
            Elements = new BitArray(alertBytes);
        }
        public bool this[int index]
        {
            get
            {
                int mappedIndex = GetMappedIndex(index);
                return Elements[mappedIndex];
            }
            set
            {
                int mappedIndex = GetMappedIndex(index);
                Elements[mappedIndex] = value;
            }
        }
        private int GetMappedIndex(int intendedIndex)
        {
            int bytesCount = intendedIndex / 8;
            int offset = 8 - (intendedIndex % 8);

            return (bytesCount * 8) + offset - 1;
        }
        private byte[] GetBytesFromHexString(string hexString)
        {
            hexString = hexString.Trim();
            return System.Linq.Enumerable.Range(0, hexString.Length)
                            .Where(x => x % 2 == 0)
                            .Select(x => Convert.ToByte(hexString.Substring(x, 2), 16))
                            .ToArray();
        }
    }
}
