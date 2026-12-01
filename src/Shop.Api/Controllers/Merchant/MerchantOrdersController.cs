using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.IRepositories;
using Shop.BLL.Response_VM;
using Shop.DAL.Models;
using Shop.DAL.ViewModels;

namespace Shop.Api.Controllers.Merchant;

/// <summary>
/// Merchant orders endpoints: a paged list and a per-order status update.
/// JWT-protected under <c>api/merchant/orders</c>.
/// </summary>
[ApiController]
[Authorize(Roles = "Merchant")]
[Route("api/merchant/orders")]
public class MerchantOrdersController : ControllerBase
{
    private readonly IRepoWrapper _repo;
    private readonly Shop.Application.Orders.OrderFulfillmentService _fulfillment;
    private readonly IMapper _mapper;

    /// <summary>
    /// Creates a new <see cref="MerchantOrdersController"/>.
    /// </summary>
    /// <param name="repo">Unit-of-work repository wrapper.</param>
    /// <param name="mapper">AutoMapper instance.</param>
    public MerchantOrdersController(
        IRepoWrapper repo,
        IMapper mapper,
        Shop.Application.Orders.OrderFulfillmentService fulfillment)
    {
        _repo = repo;
        _mapper = mapper;
        _fulfillment = fulfillment;
    }

    /// <summary>
    /// Returns a page of orders with the total count. Paging is clamped via the
    /// shared helper and the total count is captured before Skip/Take.
    /// </summary>
    /// <param name="page">1-based page number (clamped to &gt;= 1).</param>
    /// <param name="pageSize">Page size (clamped to 1-100, default 12).</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResultVM<MerchantOrderListItemVM>>>> GetOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        [FromQuery] string? search = null,
        [FromQuery] int? statusId = null,
        [FromQuery] PaymentStatus? paymentStatus = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        if (search?.Length > 100 || statusId is <= 0 ||
            (paymentStatus.HasValue && !Enum.IsDefined(typeof(PaymentStatus), paymentStatus.Value)) ||
            (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date) ||
            toDate?.Date == DateTime.MaxValue.Date)
            return BadRequest(ApiResponse<PagedResultVM<MerchantOrderListItemVM>>.Fail("Invalid order filters.", 400));

        (int clampedPage, int clampedPageSize) = PagingHelper.Clamp(page, pageSize);

        IQueryable<Order> query = _repo._Order.Query().Include(o => o.Customer).Include(o => o.StatusDefinition);
        query = Shop.Api.Adapters.MerchantOrderListFilter.Apply(query, search, statusId, paymentStatus, fromDate, toDate);

        // Count before paging so the admin list keeps a stable total.
        int totalCount = await query.CountAsync();

        List<Order> orders = await query
            .OrderByDescending(o => o.PlacedAt)
            .ThenByDescending(o => o.Id)
            .Skip((clampedPage - 1) * clampedPageSize)
            .Take(clampedPageSize)
            .ToListAsync();

        var result = new PagedResultVM<MerchantOrderListItemVM>
        {
            Items = _mapper.Map<List<MerchantOrderListItemVM>>(orders),
            TotalCount = totalCount,
            Page = clampedPage,
            PageSize = clampedPageSize
        };

        return Ok(ApiResponse<PagedResultVM<MerchantOrderListItemVM>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<Shop.Api.Contracts.Merchant.OrderDetailsResponse>>> GetDetails(int id,
        [FromServices] Shop.Api.Adapters.MerchantOrderDetailsReader reader)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await reader.ReadAsync(id, HttpContext.RequestAborted);
        return result is null
            ? NotFound(ApiResponse<Shop.Api.Contracts.Merchant.OrderDetailsResponse>.Fail("Order not found", 404))
            : Ok(ApiResponse<Shop.Api.Contracts.Merchant.OrderDetailsResponse>.Ok(result));
    }

    /// <summary>
    /// Updates the status of a single order. Returns 404 when the order does
    /// not exist.
    /// </summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="request">The new status.</param>
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request)
    {
        var outcome = await _fulfillment.ChangeStatusAsync(new(id, request.StatusId, request.Status.HasValue ?
            Enum.Parse<Shop.Application.Orders.FulfillmentStatus>(request.Status.Value.ToString()) : null), HttpContext.RequestAborted);
        return Shop.Api.Mapping.OrderOutcomeMapper.Map(outcome);
    }
}
