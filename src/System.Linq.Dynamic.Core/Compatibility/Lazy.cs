#if NET35
namespace System.Threading;

internal sealed class Lazy<T>(Func<T> valueFactory) where T : class
{
    private readonly Func<T> _valueFactory = valueFactory;
    private T? _value;

    public T Value
    {
        get
        {
            var value = Interlocked.CompareExchange(ref _value, null, null);
            if (value != null)
            {
                return value;
            }

            value = _valueFactory();
            return Interlocked.CompareExchange(ref _value, value, null) ?? value;
        }
    }
}
#endif