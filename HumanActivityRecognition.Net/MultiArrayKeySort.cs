namespace HumanActivityRecognition.Net;
public static class MultiArrayKeySort<T> where T : IComparable<T>
{
    public static void InsertionSort(T[,] arr, int rowIndex, Action<int, int> swap)
    {
        for (int column = 1; column < arr.GetLength(1); column++)
        {
            int tColumn = column;
            while (tColumn > 0 && arr[rowIndex, tColumn - 1].CompareTo(arr[rowIndex, tColumn]) > 0)
            {
                swap(tColumn, tColumn - 1);
                tColumn--;
            }
        }
    }

    public static void QuickSort(T[,] arr, int rowIndex, Action<int, int> swap)
    {
        int low = 0;
        int high = arr.GetLength(1) - 1; // Get the number of columns
        QuickSort(arr, rowIndex, low, high, swap);
    }

    private static void QuickSort(T[,] arr, int rowIndex, int low, int high, Action<int, int> swap)
    {
        if (low < high)
        {
            int pi = Partition(arr, rowIndex, low, high, swap);

            QuickSort(arr, rowIndex, low, pi - 1, swap);
            QuickSort(arr, rowIndex, pi + 1, high, swap);
        }
    }

    private static int Partition(T[,] arr, int rowIndex, int low, int high, Action<int, int> swap)
    {
        T pivot = arr[rowIndex, high];
        int i = low - 1;

        for (int j = low; j <= high - 1; j++)
        {
            if (arr[rowIndex, j].CompareTo(pivot) < 0)
            {
                i++;
                swap(i, j);
            }
        }
        swap(i + 1, high);
        return i + 1;
    }
}
