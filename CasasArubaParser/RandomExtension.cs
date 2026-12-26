using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CasasArubaParser
{
    public static class RandomExtension
    {
        public static void Shuffle<T>(this Random rng, T[] array)
        {
            for (long l = 0; l < array.LongLength - 1; ++l)
            {
                long j = rng.NextInt64(l, array.LongLength);
                (array[l], array[j]) = (array[j], array[l]);
            }
        }

        public static void Shuffle<T>(this Random rng, List<T> array)
        {
            int length = array.Count;
            for (int l = 0; l < length - 1; ++l)
            {
                int j = rng.Next(l, length);
                (array[l], array[j]) = (array[j], array[l]);
            }
        }


        public static void Shuffle<T>(this Random rng, IList<T> array)
        {
            int length = array.Count;
            for (int l = 0; l < length - 1; ++l)
            {
                int j = rng.Next(l, length);
                (array[l], array[j]) = (array[j], array[l]);
            }
        }

        public static void Shuffle<T>(this Random rng, Span<T> array)
        {
            for (int l = 0; l < array.Length - 1; ++l)
            {
                int j = rng.Next(l, array.Length);
                (array[l], array[j]) = (array[j], array[l]);
            }
        }
    }
}
