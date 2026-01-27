using System;
using System.Net;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeTest.Core.Exceptions;
using Microsoft.AspNetCore.Http;

namespace PortfolioService.Api.Validations
{
  public class ExceptionHandlingMiddleware
  {
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
      _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
      try
      {
        await _next(context);
      }
      catch (Exception ex)
      {
        await HandleExceptionAsync(context, ex);
      }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
      context.Response.ContentType = "application/json";

      var statusCode = exception switch
      {
        CurrencyConversionException => (int)HttpStatusCode.BadRequest,
        KeyNotFoundException => (int)HttpStatusCode.NotFound,
        _ => (int)HttpStatusCode.InternalServerError
      };

      var response = new { error = exception.Message };

      context.Response.StatusCode = statusCode;
      await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
  }
}