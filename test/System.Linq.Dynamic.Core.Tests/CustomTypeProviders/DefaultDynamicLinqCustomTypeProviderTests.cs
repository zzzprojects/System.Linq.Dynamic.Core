using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Tests.TestClasses;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace System.Linq.Dynamic.Core.Tests.CustomTypeProviders;

public class DefaultDynamicLinqCustomTypeProviderTests
{
    private readonly IList<Type> _additionalTypes =
    [
        typeof(DirectoryInfo),
        typeof(DefaultDynamicLinqCustomTypeProviderTests)
    ];

    private readonly DefaultDynamicLinqCustomTypeProvider _sut;

    public DefaultDynamicLinqCustomTypeProviderTests()
    {
        _sut = new DefaultDynamicLinqCustomTypeProvider(ParsingConfig.Default, _additionalTypes);
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveType_NotFound_ReturnsNull()
    {
        // Act
        var type1 = _sut.ResolveType("this_is_not_found");
        var type2 = _sut.ResolveType("this_is_also_not_found");
        var type3 = _sut.ResolveType("this_is_still_not_found");

        // Assert
        type1.Should().BeNull();
        type2.Should().BeNull();
        type3.Should().BeNull();
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveSystemType()
    {
        // Act
        var type1 = _sut.ResolveType(typeof(DirectoryInfo).FullName!);
        var type2 = _sut.ResolveType(typeof(DirectoryInfo).FullName!);

        // Assert
        type1.Should().Be(typeof(DirectoryInfo));
        type2.Should().Be(typeof(DirectoryInfo));
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_GetCustomTypes()
    {
        // Act
        var types = _sut.GetCustomTypes();

        // Assert
        types.Count.Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetCustomTypes_ReflectsAdditionalTypesAccordingToCacheSetting(bool cacheCustomTypes)
    {
        // Arrange
        var additionalTypes = new List<Type> { typeof(DirectoryInfo) };
        var provider = new DefaultDynamicLinqCustomTypeProvider(new ParsingConfig(), additionalTypes, cacheCustomTypes);
        var first = provider.GetCustomTypes();
        additionalTypes.Add(typeof(Uri));

        // Act
        var second = provider.GetCustomTypes();

        // Assert
        first.Should().NotContain(typeof(Uri));
        if (cacheCustomTypes)
        {
            second.Should().BeSameAs(first).And.NotContain(typeof(Uri));
        }
        else
        {
            second.Should().NotBeSameAs(first).And.Contain(typeof(Uri));
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task GetCustomTypes_ConcurrentCalls_AreSerialized(bool cacheCustomTypes, bool separateProviders)
    {
        // Arrange
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var token = cancellation.Token;
        var additionalTypes = new BlockingTypeList();
        var secondCallStarted = new ManualResetEventSlim();
        var config = new ParsingConfig();
        var firstProvider = new DefaultDynamicLinqCustomTypeProvider(config, additionalTypes, cacheCustomTypes);
        var secondProvider = separateProviders
            ? new DefaultDynamicLinqCustomTypeProvider(config, additionalTypes, cacheCustomTypes)
            : firstProvider;

        // Act
        var first = Task.Factory.StartNew(firstProvider.GetCustomTypes, token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task<HashSet<Type>>? second = null;
        bool overlapped;
        HashSet<Type>[] results;
        try
        {
            try
            {
                if (!additionalTypes.FirstEnumerationStarted.Wait(TimeSpan.FromSeconds(30), token))
                {
                    throw new TimeoutException("The first enumeration did not start.");
                }

                second = Task.Factory.StartNew(() =>
                {
                    secondCallStarted.Set();
                    return secondProvider.GetCustomTypes();
                }, token, TaskCreationOptions.LongRunning, TaskScheduler.Default);

                if (!secondCallStarted.Wait(TimeSpan.FromSeconds(30), token))
                {
                    throw new TimeoutException("The second call did not start.");
                }

                overlapped = additionalTypes.ConcurrentEnumerationStarted.Wait(TimeSpan.FromSeconds(2), token);
            }
            finally
            {
                additionalTypes.ReleaseFirstEnumeration.Set();
            }

            var allCalls = Task.WhenAll(first, second);
            var cancelled = new TaskCompletionSource<bool>();
            using (token.Register(() => cancelled.TrySetCanceled()))
            {
                if (await Task.WhenAny(allCalls, cancelled.Task) == cancelled.Task)
                {
                    await cancelled.Task;
                }
            }

            results = await allCalls;
        }
        finally
        {
            // Cancellation cannot stop a synchronous provider call already in progress.
            Task outstanding = second == null ? first : Task.WhenAll(first, second);
            _ = outstanding.ContinueWith(task =>
            {
                _ = task.Exception;
                additionalTypes.Dispose();
                secondCallStarted.Dispose();
            }, TaskScheduler.Default);
        }

        // Assert
        overlapped.Should().BeFalse("custom type discovery must not run concurrently");
        results[0].Should().Contain(typeof(DirectoryInfo));
        results[1].Should().Contain(typeof(DirectoryInfo));
        if (cacheCustomTypes && !separateProviders)
        {
            results[1].Should().BeSameAs(results[0]);
            additionalTypes.EnumerationCount.Should().Be(1);
        }
        else
        {
            results[1].Should().NotBeSameAs(results[0]);
            additionalTypes.EnumerationCount.Should().Be(2);
        }
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveType_Defined_ReturnsType()
    {
        // Act
        var result = _sut.ResolveType(typeof(DefaultDynamicLinqCustomTypeProviderTests).FullName!);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveTypeBySimpleName_UsesAdditionalTypes()
    {
        // Act
        var result = _sut.ResolveTypeBySimpleName(nameof(TestClassWithDynamicLinqAttribute));

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveTypeBySimpleName_UsesTypesMarkedWithDynamicLinqTypeAttribute()
    {
        // Act
        var result = _sut.ResolveTypeBySimpleName(nameof(DirectoryInfo));

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void DefaultDynamicLinqCustomTypeProvider_ResolveTypeBySimpleName_UnknownReturnsNull()
    {
        // Act
        var result = _sut.ResolveTypeBySimpleName("Dummy123");

        // Assert
        result.Should().BeNull();
    }

    private sealed class BlockingTypeList : Collection<Type>, IEnumerable<Type>, IDisposable
    {
        private int _enumerationCount;
        private int _activeEnumerations;

        public BlockingTypeList() => Add(typeof(DirectoryInfo));

        public ManualResetEventSlim FirstEnumerationStarted { get; } = new();
        public ManualResetEventSlim ConcurrentEnumerationStarted { get; } = new();
        public ManualResetEventSlim ReleaseFirstEnumeration { get; } = new();
        public int EnumerationCount => _enumerationCount;

        IEnumerator<Type> IEnumerable<Type>.GetEnumerator()
        {
            var enumeration = Interlocked.Increment(ref _enumerationCount);
            if (Interlocked.Increment(ref _activeEnumerations) > 1)
            {
                ConcurrentEnumerationStarted.Set();
            }

            try
            {
                if (enumeration == 1)
                {
                    FirstEnumerationStarted.Set();
                    if (!ReleaseFirstEnumeration.Wait(TimeSpan.FromSeconds(30)))
                    {
                        throw new TimeoutException("The first enumeration was not released.");
                    }
                }

                foreach (var type in Items)
                {
                    yield return type;
                }
            }
            finally
            {
                Interlocked.Decrement(ref _activeEnumerations);
            }
        }

        public void Dispose()
        {
            FirstEnumerationStarted.Dispose();
            ConcurrentEnumerationStarted.Dispose();
            ReleaseFirstEnumeration.Dispose();
        }
    }
}