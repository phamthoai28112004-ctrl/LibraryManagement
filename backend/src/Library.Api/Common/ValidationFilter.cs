using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Library.Api.Common;

/// <summary>Chạy FluentValidation cho từng tham số action; lỗi → 400 ApiResponse.</summary>
public class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new List<ApiErrorItem>();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            errors.AddRange(result.Errors.Select(e => new ApiErrorItem(ToCamelCasePath(e.PropertyName), e.ErrorMessage)));
        }

        if (errors.Count > 0)
        {
            context.Result = new BadRequestObjectResult(ApiResponse.Fail("Dữ liệu không hợp lệ.", errors));
            return;
        }

        await next();
    }

    private static string? ToCamelCasePath(string propertyName)
        => string.IsNullOrEmpty(propertyName)
            ? null
            // Dùng đúng chính sách đặt tên của JSON để tên trường khớp với body ("ISBN" → "isbn", "MaNXB" → "maNXB").
            : string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
