using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace CasasArubaParser
{
    public static class Extensions
    {
        public static int FindIndexOf<T>(this T[] arr, Predicate<T> predicate)
        {
            return arr.AsSpan().FindIndexOf(predicate);
        }

        public static int FindIndexOf<T>(this Span<T> arr, Predicate<T> predicate)
        {
            for (int i = 0; i < arr.Length; i++)
                if (predicate(arr[i]))
                    return i;
            return -1;
        }

     /*
        public static int FindLowerBound<T>(this List<T> arr, Predicate<T> predicate)
        {
            return CollectionsMarshal.AsSpan(arr).FindLowerBound(predicate, 0);
        }

        public static int FindLowerBound<T>(this T[] arr, Predicate<T> predicate)
        {
            return arr.AsSpan().FindLowerBound(predicate, 0);
        }

        public static int FindLowerBound<T>(this Span<T> arr, Predicate<T> predicate)
        {
            return arr.FindLowerBound(predicate, 0);
        }

        private static int FindLowerBound<T>(this Span<T> arr, Predicate<T> predicate, int baseIndex)
        {
            if (arr.Length <= 40) return FindLowerBoundBruteForce(arr, predicate, baseIndex);

            int index = arr.Slice(0,arr.Length/2).FindLowerBound(predicate, baseIndex);
            if (index >= 0) return index;

            index = arr.Slice(arr.Length / 2).FindLowerBound(predicate, baseIndex + arr.Length / 2);
            return index;
        }

        private static int FindLowerBoundBruteForce<T>(Span<T> arr, Predicate<T> predicate, int baseIndex)
        {
            int length = arr.Length;
            for (int i = 0; i < length; i++)
            {
                if (!predicate(arr[i])) return i + baseIndex;
            }
            return -1;
        }
     */


        

        /// <summary>
        /// Finds the first element that fullfills predicate between begin end end. [begin,end)
        /// </summary>
        /// <typeparam name="T">The data type</typeparam>
        /// <param name="arr">The array</param>
        /// <param name="predicate">The predicate</param>
        /// <param name="begin">The start (inclusive)</param>
        /// <param name="end">The end (exclusive)</param>
        /// <returns>The index of the first element that fullfills predicate or end if none is found.</returns>
        public static int FindLowerBound<T>(this ReadOnlySpan<T> arr, Predicate<T> predicate, int begin, int end)
        {
            while (end - begin > 40)
            {
                int mid = (begin + end) / 2;
                if (predicate(arr[mid]))
                    end = mid;
                else begin = mid;
            }
            return FindLowerBoundBruteForce(arr, predicate, begin, end);
        }

        /// <summary>
        /// Finds the first element that fullfills predicate between begin end end. [begin,end)
        /// </summary>
        /// <typeparam name="T">The data type</typeparam>
        /// <param name="arr">The array</param>
        /// <param name="predicate">The predicate</param>
        /// <param name="begin">The start (inclusive)</param>
        /// <param name="end">The end (exclusive)</param>
        /// <returns>The index of the first element that fullfills predicate or end if none is found.</returns>
        public static int FindLowerBound<T>(this List<T> arr, Predicate<T> predicate, int begin, int end) => FindLowerBound(CollectionsMarshal.AsSpan(arr), predicate, begin, end);

        /// <summary>
        /// Finds the first element that fullfills predicate.
        /// </summary>
        /// <typeparam name="T">The data type</typeparam>
        /// <param name="arr">The array</param>
        /// <param name="predicate">The predicate</param>
        /// <returns>The index of the first element that fullfills predicate or arr.Length if none is found.</returns>
        public static int FindLowerBound<T>(this ReadOnlySpan<T> arr, Predicate<T> predicate) => FindLowerBound(arr, predicate, 0, arr.Length);
  
        /// <summary>
        /// Finds the first element that fullfills predicate.
        /// </summary>
        /// <typeparam name="T">The data type</typeparam>
        /// <param name="arr">The array</param>
        /// <param name="predicate">The predicate</param>
        /// <returns>The index of the first element that fullfills predicate or arr.Length if none is found.</returns>
        public static int FindLowerBound<T>(this List<T> arr, Predicate<T> predicate) => FindLowerBound(CollectionsMarshal.AsSpan( arr), predicate);

        /// <summary>
        /// Finds the first element for which predicate is true
        /// </summary>
        /// <typeparam name="T">The data type.</typeparam>
        /// <param name="arr">The Span</param>
        /// <param name="predicate">The predicate for the search.</param>
        /// <param name="seed">The start index</param>
        /// <returns>The index of the first element for which predicate is true, or end if non is found.</returns>
        public static int ExponantialSearch<T>(this List<T> arr, Predicate<T> predicate, int seed) => ExponantialSearch(CollectionsMarshal.AsSpan(arr), predicate, seed);

        /// <summary>
        /// Finds the first element for which predicate is true
        /// </summary>
        /// <typeparam name="T">The data type.</typeparam>
        /// <param name="arr">The Span</param>
        /// <param name="predicate">The predicate for the search.</param>
        /// <param name="seed">The start index</param>
        /// <returns>The index of the first element for which predicate is true, or end if non is found.</returns>
        public static int ExponantialSearch<T>(this ReadOnlySpan<T> arr, Predicate<T> predicate, int seed) => ExponantialSearch(arr, predicate, Math.Max(seed - 10, 0), Math.Min(seed + 10, arr.Length));

        /// <summary>
        /// Finds the first element for which predicate is true
        /// </summary>
        /// <typeparam name="T">The data type.</typeparam>
        /// <param name="arr">The Span</param>
        /// <param name="predicate">The predicate for the search.</param>
        /// <param name="begin">The start index</param>
        /// <param name="end">The end for the first range.</param>
        /// <returns>The index of the first element for which predicate is true, or end if non is found.</returns>
        public static int ExponantialSearch<T>(this ReadOnlySpan<T> arr, Predicate<T> predicate, int begin, int end)
        {
            if (begin == end) return begin;
            if (predicate(arr[begin]))     
                if (begin == 0)
                    return 0;
                else
                    return ExponantialSearch(arr, predicate, Math.Max(0, begin - (end - begin) * 2), end);
            // predicate(arr[begin] = false,
            if (predicate(arr[end - 1]))  // begin = fasle, end = true, BinarySearch(begin,end)
                return FindLowerBound(arr, predicate, begin, end);
            // both false:
            if (end == arr.Length)
                return end;
            return ExponantialSearch(arr, predicate, begin, Math.Min(end + (end - begin) * 2, arr.Length));
        }

        /// <summary>
        /// Finds the first element for which predicate is true
        /// </summary>
        /// <typeparam name="T">The data type.</typeparam>
        /// <param name="arr">The Span</param>
        /// <param name="predicate">The predicate for the search.</param>
        /// <param name="begin">The start index</param>
        /// <param name="end">The end for the first range.</param>
        /// <returns>The index of the first element for which predicate is true, or end if non is found.</returns>
        public static int ExponantialSearch<T>(this List<T> arr, Predicate<T> predicate, int begin, int end) => ExponantialSearch(CollectionsMarshal.AsSpan(arr),predicate, begin, end);

        private static int FindLowerBoundBruteForce<T>(ReadOnlySpan<T> arr, Predicate<T> predicate, int begin, int end)
        {
            int i;
            for (i = begin; i < end; ++i)
                if (predicate(arr[i])) return i;
            return i;
        }
    }
}
