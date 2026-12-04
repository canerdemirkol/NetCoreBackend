using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NetCoreBackend.NArchitecture.Core.Application.Pipelines.Caching;
using NetCoreBackend.NArchitecture.Core.Mediation.Abstractions;
using NetCoreBackend.NArchitecture.Core.MultiTenancy.Constants;

namespace NetCoreBackend.NArchitecture.Core.Test.Application;

/// <summary>
/// A cache group is shared by every tenant scope: a write by the host clears what tenants cached in the group and a tenant's write clears
/// what the host cached. Entry keys stay partitioned by tenant, so nothing is read across tenants.
/// </summary>
public sealed class CacheGroupScopeTests
{
    private const string Group = "Users";
    private const string EntryKey = "GetListUser(0,10)";
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private readonly IDistributedCache _cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
    private readonly IConfiguration _configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["CacheSettings:SlidingExpirationDays"] = "2" })
        .Build();

    private sealed class ListQuery : IRequest<string>, ICachableRequest
    {
        public bool BypassCache => false;
        public string CacheKey => EntryKey;
        public string? CacheGroupKey => Group;
        public TimeSpan? SlidingExpiration => null;
    }

    private sealed class UpdateCommand : IRequest<string>, ICacheRemoverRequest
    {
        public bool BypassCache => false;
        public string? CacheKey => null;
        public string[]? CacheGroupKey => [Group];
    }

    private static IHttpContextAccessor CallerOf(Guid? tenantId)
    {
        Claim[] claims = tenantId.HasValue ? [new Claim(TenantClaimTypes.TenantId, tenantId.Value.ToString())] : [];
        return new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) } };
    }

    private Task CacheListAsync(Guid? tenantId) =>
        new CachingBehavior<ListQuery, string>(_cache, NullLogger<CachingBehavior<ListQuery, string>>.Instance, _configuration, CallerOf(tenantId))
            .Handle(new ListQuery(), _ => Task.FromResult("list"), CancellationToken.None);

    private Task UpdateAsync(Guid? tenantId) =>
        new CacheRemovingBehavior<UpdateCommand, string>(_cache, CallerOf(tenantId), NullLogger<CacheRemovingBehavior<UpdateCommand, string>>.Instance)
            .Handle(new UpdateCommand(), _ => Task.FromResult("done"), CancellationToken.None);

    [Fact]
    public async Task AHostWrite_ClearsWhatATenantCachedInTheGroup()
    {
        await CacheListAsync(TenantA);
        Assert.NotNull(await _cache.GetAsync($"t:{TenantA}:{EntryKey}"));

        await UpdateAsync(tenantId: null);

        Assert.Null(await _cache.GetAsync($"t:{TenantA}:{EntryKey}"));
    }

    [Fact]
    public async Task ATenantWrite_ClearsWhatTheHostCachedInTheGroup()
    {
        await CacheListAsync(tenantId: null);
        Assert.NotNull(await _cache.GetAsync(EntryKey));

        await UpdateAsync(TenantA);

        Assert.Null(await _cache.GetAsync(EntryKey));
    }

    [Fact]
    public async Task EntryKeys_StayPartitionedByTenant()
    {
        await CacheListAsync(TenantA);

        Assert.NotNull(await _cache.GetAsync($"t:{TenantA}:{EntryKey}"));
        Assert.Null(await _cache.GetAsync(EntryKey));
    }
}
