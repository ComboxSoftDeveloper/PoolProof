namespace PoolProof.Diagnostics;

/// <summary>
/// Наследник MemoryStream, который ничего не меняет.
///
/// MemoryStream переопределяет CopyTo и отдаёт свой внутренний массив
/// напрямую, без буфера. Но только когда GetType() возвращает именно
/// MemoryStream:
///
///     if (GetType() != typeof(MemoryStream))
///     {
///         base.CopyTo(destination, bufferSize);
///         return;
///     }
///
/// У наследника проверка не проходит, работа уходит в Stream.CopyTo, а тот
/// арендует буфер из общего пула. Этот класс переключает копирование с пути
/// без буфера на путь с арендой и больше ничего не меняет.
///
/// Исходник MemoryStream:
/// https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/IO/MemoryStream.cs
/// </summary>
public sealed class PayloadStream(byte[] buffer) : MemoryStream(buffer, writable: false);
