using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Products.Commands.AddVariant;
using Shopio.Application.Products.Commands.CreateCategory;
using Shopio.Application.Products.Commands.CreateProduct;
using Shopio.Application.Products.Commands.DeleteProduct;
using Shopio.Application.Products.Commands.DeleteVariant;
using Shopio.Application.Products.Commands.UpdateProduct;
using Shopio.Application.Products.Commands.UpdateVariant;
using Shopio.Application.Products.Queries.GetCategories;
using Shopio.Application.Products.Queries.GetFieldDefinitions;
using Shopio.Application.Products.Queries.GetProductDetail;
using Shopio.Application.Products.Queries.GetProducts;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{

    [ApiController]
    [Route("api/products")]
    [Authorize]
    public class ProductsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public ProductsController(IMediator mediator) => _mediator = mediator;

        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] string? search, [FromQuery] Guid? categoryId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetProductsQuery(search, categoryId, page, pageSize), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(result.Value!));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct)
        {
            var result = await _mediator.Send(new GetProductDetailQuery(id), ct);
            if (!result.IsSuccess) return NotFound(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<ProductDetailDto>.Ok(result.Value!));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct)
        {
            var command = new CreateProductCommand(
                request.Name, request.CategoryId, request.Description,
                request.Variants.Select(v => new ProductVariantInput(v.VariantLabel, v.Sku, v.Barcode, v.SellingPrice, v.CostPrice, v.OpeningStock, v.ReorderLevel)).ToList(),
                request.FieldValues.Select(f => new FieldValueInput(f.FieldDefinitionId, f.ValueText)).ToList());

            var result = await _mediator.Send(command, ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { productId = result.Value }, "Product created."));
        }


        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new UpdateProductCommand(id, request.Name, request.CategoryId, request.Description, request.IsActive), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { }, "Product updated."));
        }


        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var result = await _mediator.Send(new DeleteProductCommand(id), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { }, "Product deleted."));
        }


        [HttpPost("{id:guid}/variants")]
        public async Task<IActionResult> AddVariant(Guid id, [FromBody] VariantRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new AddVariantCommand(id, request.VariantLabel, request.Sku, request.Barcode, request.SellingPrice, request.CostPrice, request.OpeningStock, request.ReorderLevel), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { variantId = result.Value }, "Variant added."));
        }

        [HttpPut("variants/{variantId:guid}")]
        public async Task<IActionResult> UpdateVariant(Guid variantId, [FromBody] UpdateVariantRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new UpdateVariantCommand(variantId, request.VariantLabel, request.Sku, request.Barcode, request.SellingPrice, request.CostPrice, request.ReorderLevel), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { }, "Variant updated."));
        }


        [HttpDelete("variants/{variantId:guid}")]
        public async Task<IActionResult> DeleteVariant(Guid variantId, CancellationToken ct)
        {
            var result = await _mediator.Send(new DeleteVariantCommand(variantId), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { }, "Variant removed."));
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories(CancellationToken ct)
        {
            var result = await _mediator.Send(new GetCategoriesQuery(), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<List<CategoryDto>>.Ok(result.Value!));
        }

        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new CreateCategoryCommand(request.Name), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { categoryId = result.Value }, "Category created."));
        }

        [HttpGet("field-definitions")]
        public async Task<IActionResult> GetFieldDefinitions([FromQuery] string? appliesTo, CancellationToken ct)
        {
            var result = await _mediator.Send(new GetFieldDefinitionsQuery(appliesTo), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<List<FieldDefinitionDto>>.Ok(result.Value!));
        }
    }

    public record VariantRequest(string? VariantLabel, string? Sku, string? Barcode, decimal SellingPrice, decimal CostPrice, decimal OpeningStock, decimal ReorderLevel);
    public record UpdateVariantRequest(string? VariantLabel, string? Sku, string? Barcode, decimal SellingPrice, decimal CostPrice, decimal ReorderLevel);
    public record FieldValueRequest(Guid FieldDefinitionId, string? ValueText);
    public record CreateProductRequest(string Name, Guid? CategoryId, string? Description, List<VariantRequest> Variants, List<FieldValueRequest> FieldValues);
    public record UpdateProductRequest(string Name, Guid? CategoryId, string? Description, bool IsActive);
    public record CreateCategoryRequest(string Name);

}
