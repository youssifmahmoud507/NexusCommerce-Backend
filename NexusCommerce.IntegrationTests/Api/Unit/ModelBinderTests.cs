using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using NexusCommerce.Api.Binding;
using NexusCommerce.Api.Errors;
using NexusCommerce.Application.Abstractions.Paging;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ModelBinderTests
{
    private sealed class ProbeController
    {
        public void Idempotent([IdempotencyKey(MaxLength = 56)] IdempotencyKey key) { }

        public void Default([IdempotencyKey] IdempotencyKey key) { }

        public void Paged([PagedQuery("price", "name")] PagedRequest paging) { }
    }

    private static ModelBindingContext Context(Type modelType, string name, string method, HttpContext http)
    {
        var descriptor = new ControllerActionDescriptor
        {
            MethodInfo = typeof(ProbeController).GetMethod(method)!
        };
        var actionContext = new ActionContext(http, new RouteData(), descriptor, new ModelStateDictionary());
        var metadata = new EmptyModelMetadataProvider().GetMetadataForType(modelType);

        return DefaultModelBindingContext.CreateBindingContext(
            actionContext, new CompositeValueProvider(), metadata, bindingInfo: null, modelName: name);
    }

    private static async Task<ModelBindingContext> BindKey(string method, string? header)
    {
        var http = new DefaultHttpContext();
        if (header is not null) http.Request.Headers["Idempotency-Key"] = header;

        var context = Context(typeof(IdempotencyKey), "key", method, http);
        await new IdempotencyKeyModelBinder().BindModelAsync(context);
        return context;
    }

    private static async Task<ModelBindingContext> BindPaging(string query)
    {
        var http = new DefaultHttpContext();
        http.Request.QueryString = new QueryString(query);

        var context = Context(typeof(PagedRequest), "paging", nameof(ProbeController.Paged), http);
        await new PagedRequestModelBinder().BindModelAsync(context);
        return context;
    }

    // ---- API-10
    [Fact]
    public async Task IdempotencyKey_Valid_Binds()
    {
        var context = await BindKey(nameof(ProbeController.Default), "order-key-0123456789");

        Assert.True(context.Result.IsModelSet);
        Assert.Equal("order-key-0123456789", ((IdempotencyKey)context.Result.Model!).Value);
    }

    [Fact]
    public async Task IdempotencyKey_Missing_ReportsKeyRequired()
    {
        var context = await BindKey(nameof(ProbeController.Default), null);

        Assert.False(context.Result.IsModelSet);
        Assert.Equal("Idempotency.KeyRequired", context.ModelState["Idempotency-Key"]!.Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("has spaces in this key")]
    public async Task IdempotencyKey_Invalid_ReportsKeyInvalid(string header)
    {
        var context = await BindKey(nameof(ProbeController.Default), header);

        Assert.False(context.Result.IsModelSet);
        Assert.Equal("Idempotency.KeyInvalid", context.ModelState["Idempotency-Key"]!.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task IdempotencyKey_UsesTheAttributeMaxLength()
    {
        var tooLongFor56 = new string('a', 57);

        Assert.False((await BindKey(nameof(ProbeController.Idempotent), tooLongFor56)).Result.IsModelSet);
        Assert.True((await BindKey(nameof(ProbeController.Default), tooLongFor56)).Result.IsModelSet);
        Assert.True((await BindKey(nameof(ProbeController.Idempotent), new string('a', 56))).Result.IsModelSet);
    }

    [Fact]
    public void Providers_OnlyHandleTheirOwnTypes()
    {
        Assert.Null(new IdempotencyKeyModelBinderProvider().GetBinder(ProviderContext(typeof(string))));
        Assert.NotNull(new IdempotencyKeyModelBinderProvider().GetBinder(ProviderContext(typeof(IdempotencyKey))));
        Assert.Null(new PagedRequestModelBinderProvider().GetBinder(ProviderContext(typeof(string))));
        Assert.NotNull(new PagedRequestModelBinderProvider().GetBinder(ProviderContext(typeof(PagedRequest))));
    }

    private static ModelBinderProviderContext ProviderContext(Type type) => new TestProviderContext(type);

    private sealed class TestProviderContext : ModelBinderProviderContext
    {
        private readonly ModelMetadata _metadata;

        public TestProviderContext(Type type) =>
            _metadata = new EmptyModelMetadataProvider().GetMetadataForType(type);

        public override BindingInfo BindingInfo => new();
        public override ModelMetadata Metadata => _metadata;
        public override IModelMetadataProvider MetadataProvider => new EmptyModelMetadataProvider();
        public override IModelBinder CreateBinder(ModelMetadata metadata) => throw new NotSupportedException();
    }

    // ---- API-11
    [Fact]
    public async Task Paging_Defaults()
    {
        var context = await BindPaging(string.Empty);

        var request = Assert.IsType<PagedRequest>(context.Result.Model);
        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
        Assert.Empty(request.SortSpecs);
    }

    [Fact]
    public async Task Paging_ValidValues_AreBound()
    {
        var context = await BindPaging("?page=3&pageSize=50&sort=price:desc,name");

        var request = Assert.IsType<PagedRequest>(context.Result.Model);
        Assert.Equal(3, request.Page);
        Assert.Equal(50, request.PageSize);
        Assert.Equal(new SortSpec("price", true), request.SortSpecs[0]);
        Assert.Equal(new SortSpec("name", false), request.SortSpecs[1]);
    }

    [Theory]
    [InlineData("?pageSize=101", "pageSize", "PageSize.Invalid")]
    [InlineData("?pageSize=0", "pageSize", "PageSize.Invalid")]
    [InlineData("?page=0", "page", "Page.Invalid")]
    [InlineData("?page=abc", "page", "Page.Invalid")]
    [InlineData("?pageSize=ten", "pageSize", "PageSize.Invalid")]
    [InlineData("?sort=color:asc", "sort", "Sort.UnknownField")]
    [InlineData("?sort=price:up", "sort", "Sort.InvalidDirection")]
    [InlineData("?sort=price,price", "sort", "Sort.DuplicateField")]
    public async Task Paging_BadValues_ReportACode(string query, string key, string code)
    {
        var context = await BindPaging(query);

        Assert.False(context.Result.IsModelSet);
        Assert.Contains(context.ModelState[key]!.Errors, e => e.ErrorMessage == code);
    }

    // ---- ValidationProblem
    private static ObjectResult Problem(ModelStateDictionary state) =>
        (ObjectResult)ValidationProblem.FromModelState(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ControllerActionDescriptor(), state));

    [Fact]
    public void ModelStateCodes_AreKept_FrameworkMessagesBecomeInvalid()
    {
        var state = new ModelStateDictionary();
        state.AddModelError("page", "Page.Invalid");
        state.AddModelError("name", "The JSON value could not be converted to System.Guid. Path: $.name");

        var problem = (ProblemDetails)Problem(state).Value!;

        Assert.Equal(400, problem.Status);
        Assert.Equal("Common.ValidationFailed", problem.Extensions["code"]);
        var errors = (IDictionary<string, string[]>)problem.Extensions["errors"]!;
        Assert.Equal(new[] { "Page.Invalid" }, errors["page"]);
        Assert.Equal(new[] { "Invalid" }, errors["name"]);
        Assert.DoesNotContain("System.Guid", string.Join(" ", errors.Values.SelectMany(v => v)));
    }

    [Theory]
    [InlineData("Idempotency.KeyRequired")]
    [InlineData("Idempotency.KeyInvalid")]
    public void IdempotencyErrors_SetTheTopLevelCode(string code)
    {
        var state = new ModelStateDictionary();
        state.AddModelError("Idempotency-Key", code);

        var problem = (ProblemDetails)Problem(state).Value!;

        Assert.Equal(code, problem.Extensions["code"]);
        Assert.Equal(400, problem.Status);
    }

    [Fact]
    public void DollarPrefixedKeys_AreNormalized()
    {
        var state = new ModelStateDictionary();
        state.AddModelError("$.items[0].quantity", "bad");

        var errors = (IDictionary<string, string[]>)((ProblemDetails)Problem(state).Value!).Extensions["errors"]!;

        Assert.True(errors.ContainsKey("items[0].quantity"));
    }
}



