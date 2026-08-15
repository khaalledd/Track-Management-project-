using System.Net.Http.Json;
using System.Text.Json;
using MusicDistribution.Application.Common;
using Xunit;

namespace MusicDistribution.IntegrationTests;

public class PaginationTests : IClassFixture<MusicDistributionApiFactory>
{
    private readonly MusicDistributionApiFactory _factory;

    public PaginationTests(MusicDistributionApiFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task A_page_carries_the_totals_a_client_needs_to_render_controls()
    {
        var page = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>("/api/tracks?page=1&pageSize=3");

        Assert.Equal(3, page.GetProperty("items").GetArrayLength());
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(3, page.GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("totalCount").GetInt32() > 3);
        Assert.True(page.GetProperty("hasNextPage").GetBoolean());
        Assert.False(page.GetProperty("hasPreviousPage").GetBoolean());
    }

    [Fact]
    public async Task Total_count_describes_the_filter_not_the_page()
    {
        var client = _factory.CreateClient();

        var everything = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?pageSize=100");

        var firstPage = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?pageSize=2");

        Assert.Equal(
            everything.GetProperty("totalCount").GetInt32(),
            firstPage.GetProperty("totalCount").GetInt32());

        Assert.Equal(2, firstPage.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Consecutive_pages_do_not_repeat_rows()
    {
        var client = _factory.CreateClient();

        var one = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?page=1&pageSize=4");

        var two = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?page=2&pageSize=4");

        var idsOnPageOne = one.GetProperty("items")
            .EnumerateArray()
            .Select(t => t.GetProperty("id").GetInt32())
            .ToHashSet();

        var idsOnPageTwo = two.GetProperty("items")
            .EnumerateArray()
            .Select(t => t.GetProperty("id").GetInt32())
            .ToList();

        Assert.NotEmpty(idsOnPageTwo);
        Assert.DoesNotContain(idsOnPageTwo, idsOnPageOne.Contains);
    }

    // Clamped rather than rejected, so a client cannot pull the whole table
    // in one request and cannot 400 itself with an off-by-one page number.
    [Fact]
    public async Task An_oversized_page_size_is_capped()
    {
        var page = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>("/api/tracks?pageSize=5000");

        Assert.Equal(
            PaginationQuery.MaxPageSize,
            page.GetProperty("pageSize").GetInt32());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task A_nonsense_page_number_falls_back_to_the_first_page(int page)
    {
        var result = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>($"/api/tracks?page={page}");

        Assert.Equal(
            PaginationQuery.DefaultPage,
            result.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task Artists_are_paginated_too()
    {
        var page = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>("/api/artists?pageSize=2");

        Assert.Equal(2, page.GetProperty("items").GetArrayLength());
        Assert.True(page.GetProperty("totalCount").GetInt32() >= 2);
    }
}
