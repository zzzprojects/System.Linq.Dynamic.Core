using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Expressions;
using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace TypeProviderBenchmarks;

[DynamicLinqType]
public class MarkedType { }

public class AdditionalType { }

[DynamicLinqType]
public static class MarkedExtensions
{
    public static int BenchmarkLength(this string value) => value.Length;
}

public enum NameCase { Marked, Additional, Missing }

internal static class Fixture
{
    public static readonly Type[] AdditionalTypes = [typeof(AdditionalType)];

    public static DefaultDynamicLinqCustomTypeProvider Provider(bool cache = true) =>
        new(new ParsingConfig(), AdditionalTypes.ToList(), cache);

    public static string FullName(NameCase name) => name switch
    {
        NameCase.Marked => typeof(MarkedType).FullName!,
        NameCase.Additional => typeof(AdditionalType).FullName!,
        _ => "TypeProviderBenchmarks.MissingType"
    };

    public static string SimpleName(NameCase name) => name switch
    {
        NameCase.Marked => nameof(MarkedType),
        NameCase.Additional => nameof(AdditionalType),
        _ => "MissingType"
    };

    public static Type? Expected(NameCase name) => name switch
    {
        NameCase.Marked => typeof(MarkedType),
        NameCase.Additional => typeof(AdditionalType),
        _ => null
    };

    public static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void ValidateProvider()
    {
        var provider = Provider();
        var types = provider.GetCustomTypes();
        Check(types.Contains(typeof(MarkedType)) && types.Contains(typeof(AdditionalType)), "Custom types missing");
        var extensions = provider.GetExtensionMethods();
        Check(extensions.TryGetValue(typeof(string), out var methods) &&
              methods.Any(m => m.DeclaringType == typeof(MarkedExtensions) && m.Name == nameof(MarkedExtensions.BenchmarkLength)),
              "Extension method missing");
    }
}

[MemoryDiagnoser]
public class WarmCustomTypesBenchmarks
{
    private DefaultDynamicLinqCustomTypeProvider _provider = null!;

    [Params(true, false)]
    public bool Cache { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        Fixture.ValidateProvider();
        _provider = Fixture.Provider(Cache);
        var first = _provider.GetCustomTypes();
        var second = _provider.GetCustomTypes();
        Fixture.Check(ReferenceEquals(first, second) == Cache, "Unexpected custom type caching");
        var firstExtensions = _provider.GetExtensionMethods();
        var secondExtensions = _provider.GetExtensionMethods();
        Fixture.Check(ReferenceEquals(firstExtensions, secondExtensions) == Cache, "Unexpected extension method caching");
    }

    [Benchmark]
    public object GetCustomTypes() => _provider.GetCustomTypes();

    [Benchmark]
    public object GetExtensionMethods() => _provider.GetExtensionMethods();
}

[MemoryDiagnoser]
public class ColdCustomTypesBenchmarks
{
    private DefaultDynamicLinqCustomTypeProvider _provider = null!;

    [GlobalSetup]
    public void Validate() => Fixture.ValidateProvider();

    [IterationSetup]
    public void Setup() => _provider = Fixture.Provider();

    [Benchmark]
    public object GetCustomTypes() => _provider.GetCustomTypes();

    [Benchmark]
    public object GetExtensionMethods() => _provider.GetExtensionMethods();
}

public class DiscoveryContentionBenchmarks
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private Barrier _barrier = null!;
    private Thread[] _threads = null!;
    private DefaultDynamicLinqCustomTypeProvider[] _providers = null!;
    private HashSet<Type>?[] _results = null!;
    private Exception?[] _errors = null!;
    private volatile bool _stop;

    [Params(1, 2)]
    public int Workers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _barrier = new Barrier(Workers + 1);
        _providers = Enumerable.Range(0, Workers).Select(_ => Fixture.Provider(false)).ToArray();
        _results = new HashSet<Type>?[Workers];
        _errors = new Exception?[Workers];
        _threads = Enumerable.Range(0, Workers).Select(index => new Thread(() => Worker(index)) { IsBackground = true }).ToArray();
        foreach (var thread in _threads) thread.Start();

        try
        {
            Discover();
            Validate();
            Discover();
            Validate();
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    private void Worker(int index)
    {
        while (_barrier.SignalAndWait(Timeout))
        {
            if (_stop) return;
            try
            {
                _results[index] = _providers[index].GetCustomTypes();
            }
            catch (Exception exception)
            {
                _errors[index] = exception;
            }

            if (!_barrier.SignalAndWait(Timeout)) return;
        }
    }

    [Benchmark]
    public void Discover()
    {
        if (!_barrier.SignalAndWait(Timeout) || !_barrier.SignalAndWait(Timeout))
            throw new TimeoutException("Discovery workers did not complete within the timeout.");
    }

    [IterationCleanup]
    public void Validate()
    {
        for (var index = 0; index < Workers; index++)
        {
            if (_errors[index] is { } error) throw new InvalidOperationException("Discovery worker failed.", error);
            Fixture.Check(_results[index]?.Contains(typeof(MarkedType)) == true &&
                          _results[index]?.Contains(typeof(AdditionalType)) == true, "Discovery worker returned unexpected types.");
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _stop = true;
        _barrier.SignalAndWait(Timeout);
        foreach (var thread in _threads)
            if (!thread.Join(Timeout)) throw new TimeoutException("Discovery worker did not stop.");
        _barrier.Dispose();
    }
}

[MemoryDiagnoser]
public class DefaultResolveBenchmarks
{
    private DefaultDynamicLinqCustomTypeProvider _provider = null!;
    private string _fullName = null!;
    private string _simpleName = null!;

    [Params(NameCase.Marked, NameCase.Additional, NameCase.Missing)]
    public NameCase Name { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _fullName = Fixture.FullName(Name);
        _simpleName = Fixture.SimpleName(Name);
        var expected = Fixture.Expected(Name);
        var validation = Fixture.Provider();
        Fixture.Check(validation.ResolveType(_fullName) == expected, "Unexpected full-name resolution");
        Fixture.Check(validation.ResolveTypeBySimpleName(_simpleName) == expected, "Unexpected simple-name resolution");
        _provider = Fixture.Provider();
    }

    [Benchmark]
    public Type? ResolveFullName() => _provider.ResolveType(_fullName);

    [Benchmark]
    public Type? ResolveSimpleName() => _provider.ResolveTypeBySimpleName(_simpleName);
}

public sealed class ExposedProvider : AbstractDynamicLinqCustomTypeProvider
{
    public ExposedProvider() : base(Fixture.AdditionalTypes.ToList()) { }
    public Type[] Find(Assembly[] assemblies) => FindTypesMarkedWithDynamicLinqTypeAttribute(assemblies);
    public Type[] Load(Assembly[] assemblies) => GetAssemblyTypesWithDynamicLinqTypeAttribute(assemblies);
    public Type? Full(Assembly[] assemblies, string name) => ResolveType(assemblies, name);
    public Type? Simple(Assembly[] assemblies, string name) => ResolveTypeBySimpleName(assemblies, name);
}

[MemoryDiagnoser]
public class AbstractProviderBenchmarks
{
    private ExposedProvider _provider = null!;
    private Assembly[] _assemblies = null!;
    private string _fullName = null!;
    private string _simpleName = null!;

    [Params(1, 3)]
    public int AssemblyCount { get; set; }

    [Params(NameCase.Marked, NameCase.Additional, NameCase.Missing)]
    public NameCase Name { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _assemblies = new[] { typeof(MarkedType).Assembly, typeof(object).Assembly, typeof(Enumerable).Assembly }.Take(AssemblyCount).ToArray();
        Fixture.Check(_assemblies.Distinct().Count() == AssemblyCount, "Assembly fixture must be distinct");
        _fullName = Fixture.FullName(Name);
        _simpleName = Fixture.SimpleName(Name);
        var validation = new ExposedProvider();
        Fixture.Check(validation.Find(_assemblies).Contains(typeof(MarkedType)), "Find failed");
        Fixture.Check(validation.Load(_assemblies).Contains(typeof(MarkedType)), "Load failed");
        Fixture.Check(validation.Full(_assemblies, _fullName) == Fixture.Expected(Name), "Unexpected full-name resolution");
        Fixture.Check(validation.Simple(_assemblies, _simpleName) == Fixture.Expected(Name), "Unexpected simple-name resolution");
        _provider = new ExposedProvider();
    }

    [Benchmark]
    public Type[] FindMarkedTypes() => _provider.Find(_assemblies);

    [Benchmark]
    public Type[] LoadMarkedTypes() => _provider.Load(_assemblies);

    [Benchmark]
    public Type? ResolveFullName() => _provider.Full(_assemblies, _fullName);

    [Benchmark]
    public Type? ResolveSimpleName() => _provider.Simple(_assemblies, _simpleName);
}

[MemoryDiagnoser]
public class ParsingBenchmarks
{
    private ParsingConfig _warmConfig = null!;
    private ParsingConfig _coldConfig = null!;

    [Params("it + 1", "Math.Abs(it)")]
    public string Expression { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var validation = Parse(new ParsingConfig()).Compile();
        Fixture.Check(validation(-2) == (Expression == "it + 1" ? -1 : 2), "Unexpected parse result");
        _warmConfig = new ParsingConfig();
        _ = Parse(_warmConfig);
    }

    [IterationSetup(Target = nameof(FreshConfig))]
    public void SetupCold() => _coldConfig = new ParsingConfig();

    [Benchmark]
    public Expression<Func<int, int>> WarmConfig() => Parse(_warmConfig);

    [Benchmark]
    public Expression<Func<int, int>> FreshConfig() => Parse(_coldConfig);

    private Expression<Func<int, int>> Parse(ParsingConfig config) =>
        DynamicExpressionParser.ParseLambda<int, int>(config, false, Expression);
}
