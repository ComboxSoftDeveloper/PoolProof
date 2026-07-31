using System.Buffers;

namespace PoolProof.Diagnostics;

/// <summary>
/// Проверки вокруг основных замеров: где проходит порог кучи больших объектов,
/// что происходит с массивом из другого пула, что происходит при двойном
/// возврате, до какого размера пул хранит массивы и сколько теряется на
/// распределении размеров.
///
/// Прирост кучи больших объектов сюда не входит, он вынесен в LohGrowth.
///
/// Запуск: dotnet run -c Release -f net10.0 -- extra
/// </summary>
public static class Extra
{
    public static void Run()
    {
        Console.WriteLine($"Runtime: {Environment.Version}");
        Console.WriteLine($"Server GC: {System.Runtime.GCSettings.IsServerGC}");
        
        Console.WriteLine();

        ThresholdProbe();
        Console.WriteLine();

        ForeignArray();
        Console.WriteLine();
        
        DoubleReturn();
        Console.WriteLine();
        
        MaxPooledSize();
        Console.WriteLine();
        
        ByteVersusObject();
        Console.WriteLine();
        
        RealProfile();
    }

    /// <summary>
    /// Порог кучи больших объектов берут из документации, но его можно поменять
    /// настройкой, и к длине массива добавляется заголовок объекта. Поэтому
    /// порог ищется перебором, а не берётся на веру.
    /// </summary>
    private static void ThresholdProbe()
    {
        Console.WriteLine("=== Где проходит порог кучи больших объектов ===");

        int low = 1_000;
        int high = 4 * 1024 * 1024;

        Console.WriteLine($"порог из документации: {Subjects.LargeObjectThreshold:N0}");

        while (low < high)
        {
            int mid = low + (high - low) / 2;
            if (GC.GetGeneration(new byte[mid]) == 2)
            {
                high = mid;
                continue;
            }

            low = mid + 1;
        }

        Console.WriteLine($"первая длина byte[], попадающая во второе поколение: {low:N0}");
        Console.WriteLine($"размер бакета для неё: {Subjects.BucketSize(low):N0}");
        Console.WriteLine($"наибольшая длина, остающаяся в нулевом поколении: {low - 1:N0}");
    }

    /// <summary>
    /// Return принимает любой массив, а не только тот, что был получен из пула.
    /// Проверка показывает, что произойдёт, если вернуть массив, длина которого
    /// не совпадает ни с одним размером бакета.
    /// </summary>
    private static void ForeignArray()
    {
        Console.WriteLine("=== Возврат массива из другого пула, длина 1 500 ===");

        byte[] foreign = new byte[1_500];
        try
        {
            ArrayPool<byte>.Shared.Return(foreign);
            Console.WriteLine("Return принял массив без ошибки");
        }
        catch (Exception e)
        {
            Console.WriteLine($"Return отказался: {e.GetType().Name}");
            return;
        }

        byte[] small = ArrayPool<byte>.Shared.Rent(1_024);
        Console.WriteLine($"после Rent(1 024) получили длину {small.Length:N0}, это тот же массив: {ReferenceEquals(small, foreign)}");
        
        ArrayPool<byte>.Shared.Return(small);

        byte[] big = ArrayPool<byte>.Shared.Rent(2_000);
        
        Console.WriteLine($"после Rent(2 000) получили длину {big.Length:N0}, это тот же массив: {ReferenceEquals(big, foreign)}");
        Console.WriteLine(big.Length < 2_000
            ? "массив короче запрошенного - пул выдал непригодный буфер"
            : "массив не короче запрошенного");
        
        ArrayPool<byte>.Shared.Return(big);
    }

    /// <summary>
    /// Возврат одного и того же массива дважды не запрещён проверкой. Если пул
    /// сохранит его дважды, две независимые аренды получат один и тот же буфер.
    /// </summary>
    private static void DoubleReturn()
    {
        Console.WriteLine("=== Двойной возврат одного массива ===");

        byte[] array = ArrayPool<byte>.Shared.Rent(4_096);

        ArrayPool<byte>.Shared.Return(array);
        ArrayPool<byte>.Shared.Return(array);

        byte[] first = ArrayPool<byte>.Shared.Rent(4_096);
        byte[] second = ArrayPool<byte>.Shared.Rent(4_096);

        Console.WriteLine($"две аренды подряд вернули один и тот же массив: {ReferenceEquals(first, second)}");

        ArrayPool<byte>.Shared.Return(first);
        if (!ReferenceEquals(first, second))
        {
            ArrayPool<byte>.Shared.Return(second);
        }
    }

    /// <summary>
    /// Выше некоторого размера пул массивы не хранит и на каждую аренду выделяет
    /// новый. Граница ищется перебором степеней двойки: массив считается
    /// сохранённым, если вторая аренда вернула тот же экземпляр.
    /// </summary>
    private static void MaxPooledSize()
    {
        Console.WriteLine("=== До какого размера пул хранит массивы ===");
        Console.WriteLine($"{"Размер",14}{"Shared",10}{"Create()",12}");

        ArrayPool<byte> created = ArrayPool<byte>.Create();
        for (int size = 1 << 16; size <= 1 << 27; size <<= 1)
        {
            Console.WriteLine($"{size,14:N0}{Pooled(ArrayPool<byte>.Shared, size),10}{Pooled(created, size),12}");
        }
    }

    private static string Pooled(ArrayPool<byte> pool, int size)
    {
        byte[] first = pool.Rent(size);
        pool.Return(first);

        byte[] second = pool.Rent(size);
        bool same = ReferenceEquals(first, second);

        pool.Return(second);
        return same ? "хранит" : "нет";
    }

    /// <summary>
    /// Удержание объектов после возврата возможно только для массивов, которые
    /// содержат ссылки. Для массива байт возвращать нечего, и очистка нужна
    /// лишь для того, чтобы следующий арендатор не увидел данные прошлого.
    /// </summary>
    private static void ByteVersusObject()
    {
        Console.WriteLine("=== Видит ли следующий арендатор данные прошлого ===");

        byte[] first = ArrayPool<byte>.Shared.Rent(1_024);
        for (int i = 0; i < 16; i++)
        {
            first[i] = 0xAB;
        }

        ArrayPool<byte>.Shared.Return(first);

        byte[] second = ArrayPool<byte>.Shared.Rent(1_024);

        int dirty = 0;
        for (int i = 0; i < 16; i++)
        {
            if (second[i] == 0xAB)
            {
                dirty++;
            }
        }

        ArrayPool<byte>.Shared.Return(second, clearArray: true);

        byte[] third = ArrayPool<byte>.Shared.Rent(1_024);

        int clean = 0;
        for (int i = 0; i < 16; i++)
        {
            if (third[i] == 0)
            {
                clean++;
            }
        }

        ArrayPool<byte>.Shared.Return(third);

        Console.WriteLine($"после возврата без очистки байт от прошлого арендатора из 16: {dirty}");
        Console.WriteLine($"после возврата с очисткой нулевых байт из 16: {clean}");
    }

    /// <summary>
    /// Таблица округления показывает потери на отдельных размерах. Здесь
    /// считается суммарная потеря на распределении, похожем на живую нагрузку:
    /// тела запросов, сетевые буферы и куски файлов.
    /// </summary>
    private static void RealProfile()
    {
        Console.WriteLine("=== Суммарная потеря на распределении размеров ===");

        Report("тела HTTP-запросов", [180, 240, 512, 700, 1_100, 1_800, 2_500, 4_300, 7_000, 12_000]);
        Report("сетевые буферы", [1_460, 1_460, 1_460, 1_500, 8_192, 9_000]);
        
        Report("куски файлов", [4_096, 16_384, 32_768, 65_536, 81_920]);
        Report("степени двойки", [1_024, 4_096, 16_384, 65_536]);
    }

    private static void Report(string name, int[] sizes)
    {
        long asked = 0;
        long got = 0;

        foreach (int size in sizes)
        {
            byte[] array = ArrayPool<byte>.Shared.Rent(size);
            
            asked += size;
            got += array.Length;
            
            ArrayPool<byte>.Shared.Return(array);
        }

        double share = (double)(got - asked) / got * 100;
        Console.WriteLine($"{name,-22} просили {asked,10:N0}  получили {got,10:N0}  впустую {share,5:N1}%");
    }
}
