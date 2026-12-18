using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();


builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.WithProperty(
            "Environment",
            context.HostingEnvironment.EnvironmentName);
});
builder.Services.AddHttpClient();

var app = builder.Build();
app.Use(async (context, next) =>
{
    var correlationId =
        context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
        ?? Guid.NewGuid().ToString();

    context.Items["CorrelationId"] = correlationId;

    context.Response.Headers["X-Correlation-ID"] = correlationId;

    await next();
});

app.MapPost("/orders/{orderId}", async (
    int orderId,
    HttpContext context,
    ILogger<Program> logger,
    IHttpClientFactory httpClientFactory) =>
{
    var correlationId =
        context.Items["CorrelationId"]?.ToString();

    logger.LogInformation(
        "Order {OrderId} created",
        orderId);

    var client = httpClientFactory.CreateClient();

    client.DefaultRequestHeaders.Add(
        "X-Correlation-ID",
        correlationId);

    var response = await client.PostAsync(
        $"http://localhost:5035/payments/{orderId}",
        null);

    var paymentResult = await response.Content.ReadAsStringAsync();

    logger.LogInformation(
        "Payment service responded with {StatusCode}",
        response.StatusCode);

    return Results.Ok(new
    {
        OrderId = orderId,
        CorrelationId = correlationId,
        PaymentResponse = paymentResult
    });
}); 




// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


app.MapControllers();

app.Run();
