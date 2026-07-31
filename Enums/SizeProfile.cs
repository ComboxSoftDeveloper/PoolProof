namespace PoolProof.Enums;

/// <summary>
/// Профиль размеров, под которые арендуются массивы: ровно степень двойки,
/// на единицу больше степени двойки, размер сетевого буфера и размер буфера
/// по умолчанию у Stream.CopyTo.
/// </summary>
public enum SizeProfile
{
    PowerOfTwo,
    JustOver,
    Network,
    StreamCopy,
}
