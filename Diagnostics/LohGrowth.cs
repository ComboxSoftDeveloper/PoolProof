using System.Buffers;

namespace PoolProof.Diagnostics;

/// <summary>
/// Отчёты про кучу больших объектов.
///
/// GC.GetGCMemoryInfo возвращает состояние на момент последней завершённой
/// сборки, а не текущее. Поэтому перед каждым чтением размера кучи идёт
/// принудительная полная сборка, и притом дважды: после первой могут
/// отработать финализаторы.
///
/// Отчёты разнесены по разным аргументам намеренно. Все они работают с общим
/// пулом, и в одном процессе первый оставлял бы после себя массивы, а
/// следующий показывал бы нулевой прирост там, где его быть не должно.
///
/// Запуск:
///   dotnet run -c Release -f net10.0 -- loh 64
///   dotnet run -c Release -f net10.0 -- seq
///   dotnet run -c Release -f net10.0 -- copy memory
///   dotnet run -c Release -f net10.0 -- copy sub
///   dotnet run -c Release -f net10.0 -- copy buffer
///   dotnet run -c Release -f net10.0 -- copy file
///   dotnet run -c Release -f net10.0 -- copy async
/// </summary>
public static class LohGrowth
{
    /// <summary>
    /// Размер буфера по умолчанию у Stream.CopyTo. Берётся из Subjects, чтобы
    /// не разъехался с остальными замерами.
    /// </summary>
    private const int CopyBufferSize = Subjects.StreamCopyBuffer;

    /// <summary>
    /// Размер, до которого пул округляет этот запрос. Считается тем же методом,
    /// что и в отчётах, а не вписан числом.
    /// </summary>
    private static readonly int BucketSize = Subjects.BucketSize(Subjects.StreamCopyBuffer);

    /// <summary>
    /// Сколько данных прогоняется через CopyTo. Больше буфера намеренно: иначе
    /// Stream.CopyTo урежет размер буфера до остатка потока и померится не то.
    /// </summary>
    private const int PayloadSize = 4 * 1024 * 1024;

    // ------------------------------------------------------------------
    // Прирост при одновременном удержании буферов.
    // ------------------------------------------------------------------

    public static void RunGrowth(int[] counts)
    {
        Header();
        Generations();

        Console.WriteLine();

        Console.WriteLine("=== Прирост кучи больших объектов, буферы удерживаются одновременно ===");
        Console.WriteLine($"{"Буферов",10}{"new, КБ",14}{"Rent, КБ",14}{"Ожидалось",14}{"Rent выделил, Б",18}");

        // Точка отсчёта снимается один раз, а не перед каждой строкой.
        //
        // Причина: пул хранит выданные массивы. Если мерить прирост отдельно
        // для каждого количества, то на 32 буферах шестнадцать уже лежали бы
        // в пуле и прирост вышел бы вдвое меньше ожидаемого. От одной точки
        // отсчёта каждая строка показывает, сколько пул удерживает всего,
        // и совпадает с произведением количества на размер бакета.
        Settle();

        long poolBase = LargeHeapSize();
        foreach (int count in counts)
        {
            long allocatedBefore = AllocatedBytes();

            long pool = HoldAndMeasure(usePool: true, count, poolBase);
            long allocated = AllocatedBytes() - allocatedBefore;

            Settle();

            long newBase = LargeHeapSize();
            long plain = HoldAndMeasure(usePool: false, count, newBase);

            long expected = (long)count * BucketSize / 1024;
            Console.WriteLine($"{count,10}{plain / 1024,14:N0}{pool / 1024,14:N0}{expected,14:N0}{allocated,18:N0}");
        }

        Console.WriteLine();

        Console.WriteLine("Колонка Rent должна совпасть с ожидаемой. Колонка new - нули:");
        Console.WriteLine($"{CopyBufferSize:N0} байт остаются в нулевом поколении.");
    }

    /// <summary>
    /// Массивы удерживаются до второго чтения, поэтому принудительная сборка
    /// их не заберёт и в размер кучи войдут все.
    /// </summary>
    private static long HoldAndMeasure(bool usePool, int count, long baseline)
    {
        byte[][] hold = new byte[count][];
        for (int i = 0; i < count; i++)
        {
            hold[i] = usePool ? ArrayPool<byte>.Shared.Rent(CopyBufferSize) : new byte[CopyBufferSize];
            hold[i][0] = 1;
        }

        Settle();
        
        long after = LargeHeapSize();
        GC.KeepAlive(hold);

        if (usePool)
        {
            for (int i = 0; i < count; i++)
            {
                ArrayPool<byte>.Shared.Return(hold[i]);
            }
        }

        return after - baseline;
    }

    // ------------------------------------------------------------------
    // Прирост, когда буферы берут и возвращают по очереди.
    // ------------------------------------------------------------------

    /// <summary>
    /// Обратная сторона той же истории и главное возражение к ней: если буфер
    /// не удерживают, а сразу возвращают, пулу хватает одного массива, сколько
    /// бы раз его ни просили. Именно на это ссылается команда рантайма,
    /// объясняя, почему размер буфера у Stream.CopyTo не стали менять.
    ///
    /// Отдельный процесс нужен потому, что после отчёта loh в пуле уже лежат
    /// массивы и прирост оказался бы нулевым по другой причине.
    /// </summary>
    public static void RunSequential()
    {
        Header();

        const int count = 64;

        Settle();

        long allocatedBefore = AllocatedBytes();
        long before = LargeHeapSize();

        for (int i = 0; i < count; i++)
        {
            byte[] array = ArrayPool<byte>.Shared.Rent(CopyBufferSize);
            array[0] = 1;

            ArrayPool<byte>.Shared.Return(array);
        }

        long allocated = AllocatedBytes() - allocatedBefore;

        Settle();
        long growth = LargeHeapSize() - before;

        Console.WriteLine("=== Прирост кучи больших объектов, буферы берут и возвращают по очереди ===");
        Console.WriteLine($"{"Запросов",12}{"Прирост, КБ",16}{"Удержанием было бы",22}{"Выделено, Б",16}");
        Console.WriteLine($"{count,12}{growth / 1024,16:N0}{(long)count * BucketSize / 1024,22:N0}{allocated,16:N0}");
        
        Console.WriteLine();
        
        Console.WriteLine("Пулу хватает одного массива: он же и возвращается каждый раз.");
        Console.WriteLine("Массив при этом остаётся в куче больших объектов навсегда, но он один.");
    }

    // ------------------------------------------------------------------
    // Настоящий Stream.CopyTo.
    // ------------------------------------------------------------------

    /// <summary>
    /// Проверка на настоящем копировании потока, а не на прямом вызове Rent.
    ///
    /// Каждый вид потока проверяется в своём процессе: после первого же
    /// копирования, которое взяло буфер, он остаётся в пуле, и все следующие
    /// показали бы ноль независимо от того, берут они буфер или нет.
    /// </summary>
    public static void RunCopy(string kind)
    {
        Header();

        byte[] payload = new byte[PayloadSize];

        Console.WriteLine("=== Stream.CopyTo: прирост кучи больших объектов и выделено байт ===");
        Console.WriteLine($"{"Что копируем",-48}{"Прирост",15}{"Выделено",16}");

        switch (kind)
        {
            case "memory":
                Row("MemoryStream точного типа, CopyTo(dest)", Copy(new MemoryStream(payload, writable: false), 0, async: false));
                break;

            case "sub":
                Row("наследник MemoryStream, CopyTo(dest)", Copy(new PayloadStream(payload), 0, async: false));
                Row("он же второй раз в том же процессе", Copy(new PayloadStream(payload), 0, async: false));
                break;

            case "buffer":
                Row($"наследник MemoryStream, CopyTo(dest, {65_536:N0})", Copy(new PayloadStream(payload), 65_536, async: false));
                break;

            case "file":
                Row("FileStream, CopyTo(dest)", CopyFile(payload));
                break;

            case "async":
                Row("наследник MemoryStream, CopyToAsync(dest)", Copy(new PayloadStream(payload), 0, async: true));
                break;

            default:
                Console.WriteLine($"неизвестный вид потока: {kind}");
                Console.WriteLine("допустимые: memory, sub, buffer, file, async");
                return;
        }

        Console.WriteLine();
        Console.WriteLine($"Буфер по умолчанию {CopyBufferSize:N0} округляется до {BucketSize:N0}.");
    }

    private static void Row(string name, (long Growth, long Allocated) result)
    {
        Console.WriteLine($"{name,-48}{result.Growth / 1024,12:N0} КБ{result.Allocated,14:N0} Б");
    }

    /// <summary>
    /// Возвращает две величины: прирост кучи больших объектов и выделено байт.
    /// Первая отвечает на вопрос, сколько осталось лежать, вторая - сколько
    /// было запрошено. Они расходятся там, где пул успел выпустить массив.
    /// </summary>
    private static (long Growth, long Allocated) Copy(Stream source, int bufferSize, bool async)
    {
        Settle();

        long allocatedBefore = AllocatedBytes();
        long before = LargeHeapSize();

        using (source)
        {
            if (async)
            {
                source.CopyToAsync(Stream.Null).GetAwaiter().GetResult();
            }
            else if (bufferSize == 0)
            {
                source.CopyTo(Stream.Null);
            }
            else
            {
                source.CopyTo(Stream.Null, bufferSize);
            }
        }

        long allocated = AllocatedBytes() - allocatedBefore;
        Settle();

        return (LargeHeapSize() - before, allocated);
    }

    /// <summary>
    /// Тот же замер на файле. Переопределяет ли FileStream метод CopyTo -
    /// вопрос открытый, и отчёт отвечает на него измерением, а не рассуждением.
    /// Файл создаётся во временной папке и удаляется после замера.
    /// </summary>
    private static (long Growth, long Allocated) CopyFile(byte[] payload)
    {
        string path = Path.Combine(Path.GetTempPath(), $"poolproof-{Guid.NewGuid():N}.bin");
        try
        {
            File.WriteAllBytes(path, payload);

            Settle();

            long allocatedBefore = AllocatedBytes();
            long before = LargeHeapSize();

            using (FileStream source = File.OpenRead(path))
            {
                source.CopyTo(Stream.Null);
            }

            long allocated = AllocatedBytes() - allocatedBefore;
            Settle();

            return (LargeHeapSize() - before, allocated);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ------------------------------------------------------------------

    private static void Header()
    {
        Console.WriteLine($"Runtime: {Environment.Version}");
        
        Console.WriteLine($"Server GC: {System.Runtime.GCSettings.IsServerGC}");
        Console.WriteLine($"Logical processors: {Environment.ProcessorCount}");
        
        Console.WriteLine();
    }

    /// <summary>
    /// Таблица всех куч по порядку. Нужна, чтобы читатель мог проверить, что
    /// куча больших объектов - действительно четвёртый элемент, а не поверить
    /// на слово индексу 3 в коде.
    /// </summary>
    private static void Generations()
    {
        Settle();
        GCMemoryInfo info = GC.GetGCMemoryInfo();

        Console.WriteLine($"=== Кучи по порядку, всего элементов: {info.GenerationInfo.Length} ===");
        Console.WriteLine($"{"Индекс",8}{"Что это",-28}{"Размер, КБ",14}");

        string[] names = ["поколение 0", "поколение 1", "поколение 2", "большие объекты", "закреплённые"];
        for (int i = 0; i < info.GenerationInfo.Length; i++)
        {
            string name = i < names.Length ? names[i] : "неизвестно";
            Console.WriteLine($"{i,8}  {name,-28}{info.GenerationInfo[i].SizeAfterBytes / 1024,12:N0}");
        }
    }

    /// <summary>
    /// Выделено байт с начала работы процесса. Второй счётчик рядом с размером
    /// кучи, и меряет он другое: сколько памяти запрошено, а не сколько её
    /// осталось лежать после сборки. Размер кучи зависит от того, успел ли пул
    /// выпустить массив до второго чтения, а этот счётчик - нет.
    ///
    /// precise намеренно false. С precise: true рантайм собирает точные данные
    /// по всем потокам и делает для этого сборку мусора - а сборка здесь как раз
    /// и есть то, что пул слышит через Gen2GcCallback. Тогда счётчик портил бы
    /// соседнюю колонку, которую и должен подстраховывать. Погрешность
    /// приближённого счёта - размер незакрытых контекстов выделения, единицы
    /// килобайт, и на фоне 131 072 байт она роли не играет.
    /// </summary>
    private static long AllocatedBytes() => GC.GetTotalAllocatedBytes(precise: false);

    /// <summary>
    /// Размер кучи больших объектов. GC.GetGCMemoryInfo возвращает данные
    /// последней завершённой сборки, поэтому читать его имеет смысл только
    /// сразу после Settle.
    /// </summary>
    private static long LargeHeapSize()
    {
        GCMemoryInfo info = GC.GetGCMemoryInfo();
        return info.GenerationInfo.Length > 3 ? info.GenerationInfo[3].SizeAfterBytes : 0;
    }

    /// <summary>
    /// Принудительная сборка, после которой GC.GetGCMemoryInfo описывает
    /// текущее состояние кучи. Две подряд - потому что после первой могут
    /// отработать финализаторы и освободить ещё что-то.
    /// </summary>
    private static void Settle()
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true);
    }
}
