using System.Buffers;
using System.Runtime.CompilerServices;

namespace PoolProof.Diagnostics;

/// <summary>
/// Отчёты, которые нельзя получить из BenchmarkDotNet: он меряет время, а здесь
/// нужны размеры, поколения объектов и то, что остаётся в пуле после сборки
/// мусора.
///
/// Запуск: dotnet run -c Release -f net10.0 -- reports
/// </summary>
public static class Diagnostic
{
    public static void Run()
    {
        Console.WriteLine($"Runtime: {Environment.Version}");
        Console.WriteLine($"Cores:   {Environment.ProcessorCount}");
        
        Console.WriteLine();

        WasteReport();
        Console.WriteLine();
        
        LargeObjectReport();
        Console.WriteLine();
        
        RootingReport();
        Console.WriteLine();
        
        TrimReport();
    }

    /// <summary>
    /// Сколько памяти уходит впустую на округлении. Пул хранит массивы длиной
    /// в степень двойки, поэтому запрос округляется вверх.
    /// </summary>
    private static void WasteReport()
    {
        int[] sizes =
        [
            100, 512, 700, 1_000, 1_024, 1_025, 1_460, 1_500, 3_000, 4_096, 4_097,
            8_192, 9_000, 12_000, 32_768, 65_536, 65_537, 81_920, 84_999, 85_000, 100_000,
        ];

        Console.WriteLine("=== Округление запроса до размера бакета ===");
        Console.WriteLine($"{"Просили",12}{"Получили",12}{"Лишнее",12}{"Доля",9}");

        foreach (int size in sizes)
        {
            byte[] array = ArrayPool<byte>.Shared.Rent(size);
            int got = array.Length;
            
            ArrayPool<byte>.Shared.Return(array);

            int extra = got - size;
            double share = (double)extra / got * 100;

            Console.WriteLine($"{size,12:N0}{got,12:N0}{extra,12:N0}{share,8:N1}%");
        }
    }

    /// <summary>
    /// Порог больших объектов - 85 000 байт, а ближайшие размеры бакетов вокруг
    /// него - 65 536 и 131 072. Запрос между ними обычным new остаётся в нулевом
    /// поколении, а через пул возвращается массивом, который уже в куче больших
    /// объектов.
    /// </summary>
    private static void LargeObjectReport()
    {
        int[] sizes = [65_536, 70_000, 81_920, 84_999, 85_000, 131_072];

        Console.WriteLine("=== Поколение массива сразу после получения ===");
        Console.WriteLine($"{"Просили",12}{"new, длина",14}{"new, gen",10}{"Rent, длина",14}{"Rent, gen",11}");

        foreach (int size in sizes)
        {
            byte[] plain = new byte[size];
            int plainGen = GC.GetGeneration(plain);

            byte[] rented = ArrayPool<byte>.Shared.Rent(size);
            
            int rentedGen = GC.GetGeneration(rented);
            int rentedLength = rented.Length;
            
            ArrayPool<byte>.Shared.Return(rented);

            Console.WriteLine($"{size,12:N0}{plain.Length,14:N0}{plainGen,10}{rentedLength,14:N0}{rentedGen,11}");

            GC.KeepAlive(plain);
        }

        Console.WriteLine("Поколение 2 сразу после создания означает кучу больших объектов.");
    }

    /// <summary>
    /// Return без очистки оставляет в массиве прежнее содержимое, а пул этот
    /// массив удерживает. Для массива ссылок это значит, что объекты остаются
    /// живыми после возврата. Проверяется слабыми ссылками.
    /// </summary>
    private static void RootingReport()
    {
        Console.WriteLine("=== Держит ли пул объекты после возврата массива ===");
        Console.WriteLine($"{"повтор",8}{"без очистки",16}{"с очисткой",14}");

        for (int run = 1; run <= 5; run++)
        {
            Console.WriteLine($"{run,8}{CountAlive(clear: false),16}{CountAlive(clear: true),14}");
        }

        Console.WriteLine("Числа - сколько объектов из 64 остались живыми после сборки мусора.");
    }

    /// <summary>
    /// Собирает мусор только в первом поколении. Полная сборка разбудила бы
    /// механизм подрезания пула, и массив мог бы вылететь из него по другой
    /// причине - тогда замер показал бы не то, что нужно.
    /// </summary>
    private static int CountAlive(bool clear)
    {
        const int count = 64;
        WeakReference[] refs = new WeakReference[count];

        FillAndReturn(refs, count, clear);

        GC.Collect(1, GCCollectionMode.Forced, blocking: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(1, GCCollectionMode.Forced, blocking: true);

        int alive = 0;
        for (int i = 0; i < count; i++)
        {
            if (refs[i].IsAlive)
            {
                alive++;
            }
        }

        return alive;
    }

    /// <summary>
    /// Заполнение массива и возврат его в пул вынесены в отдельный метод
    /// намеренно.
    ///
    /// Если делать это прямо в CountAlive, то на момент сборки в его кадре
    /// остаются живыми и сам массив, и объект последней итерации. Компилятор
    /// вправе держать их в регистрах до конца метода, и сборщик считает их
    /// корнями. Из-за этого при возврате с очисткой один объект из 64 всё
    /// равно оказывался живым - и число в отчёте приходилось бы объяснять
    /// устройством замера, а не поведением пула.
    ///
    /// Присваивание null локальной переменной эту задачу не решает: в сборке
    /// Release оно ничего не меняет, потому что переменная и так перестаёт
    /// быть живой после последнего обращения. Кадр метода убирает её надёжно.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FillAndReturn(WeakReference[] refs, int count, bool clear)
    {
        object[] array = ArrayPool<object>.Shared.Rent(count);
        for (int i = 0; i < count; i++)
        {
            object item = new byte[1_024];

            array[i] = item;
            refs[i] = new WeakReference(item);
        }

        ArrayPool<object>.Shared.Return(array, clearArray: clear);
    }

    /// <summary>
    /// Общий пул подрезает себя при сборке мусора второго поколения. Отчёт
    /// показывает, сколько массивов удаётся получить обратно тем же экземпляром
    /// до сборки и после неё.
    /// </summary>
    private static void TrimReport()
    {
        const int size = 81_920;
        const int count = 32;

        Console.WriteLine("=== Что остаётся в пуле после сборки мусора ===");
        
        Console.WriteLine($"без сборки:        вернулось тех же массивов - {ReusedAfter(size, count, collect: false, pressure: false)} из {count}");
        Console.WriteLine($"после Gen2:        вернулось тех же массивов - {ReusedAfter(size, count, collect: true, pressure: false)} из {count}");
        Console.WriteLine($"Gen2 под нагрузкой: вернулось тех же массивов - {ReusedAfter(size, count, collect: true, pressure: true)} из {count}");
    }

    private static int ReusedAfter(int size, int count, bool collect, bool pressure)
    {
        byte[][] first = new byte[count][];
        for (int i = 0; i < count; i++)
        {
            first[i] = ArrayPool<byte>.Shared.Rent(size);
        }

        // IEqualityComparer<in T> контравариантен, поэтому сравнение по ссылке
        // из ReferenceEqualityComparer подходит без приведения типов.
        HashSet<byte[]> known = new(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < count; i++)
        {
            known.Add(first[i]);

            ArrayPool<byte>.Shared.Return(first[i]);
        }

        // Пул решает, подрезать ли себя, на сборке второго поколения и смотрит
        // при этом на то, сколько памяти занято. Второй вариант поднимает
        // занятость, удерживая крупный блок живым.
        byte[][]? ballast = null;
        if (pressure)
        {
            ballast = new byte[64][];
            for (int i = 0; i < ballast.Length; i++)
            {
                ballast[i] = new byte[8 * 1024 * 1024];
                ballast[i][0] = 1;
            }
        }

        if (collect)
        {
            for (int i = 0; i < 3; i++)
            {
                GC.Collect(2, GCCollectionMode.Forced, blocking: true);
                GC.WaitForPendingFinalizers();
            }
        }

        int reused = 0;

        byte[][] second = new byte[count][];
        for (int i = 0; i < count; i++)
        {
            second[i] = ArrayPool<byte>.Shared.Rent(size);
            if (known.Contains(second[i]))
            {
                reused++;
            }
        }

        for (int i = 0; i < count; i++)
        {
            ArrayPool<byte>.Shared.Return(second[i]);
        }

        GC.KeepAlive(ballast);
        return reused;
    }
}
