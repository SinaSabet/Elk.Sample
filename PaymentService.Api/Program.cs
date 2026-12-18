using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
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
app.MapPost("/payments/{orderId}", (
    int orderId,
    HttpContext context,
    ILogger<Program> logger) =>
{
    var correlationId =
        context.Items["CorrelationId"]?.ToString();

    logger.LogInformation(
        "Payment started for Order {OrderId} with CorrelationId {CorrelationId}",
        orderId,
        correlationId);

    logger.LogInformation(
        "Payment completed for Order {OrderId}",
        orderId);

    return Results.Ok(new
    {
        OrderId = orderId,
        PaymentStatus = "Successful",
        CorrelationId = correlationId
    });
});



app.Run();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


app.Run();


