using System.Diagnostics;
using MassTransit;
using Products.Api.Models;

namespace Products.Api.Consumers;

public class ProductChangeConsumer(ILogger<ProductChangeConsumer> logger) : IConsumer<Product>
{
    private static readonly ActivitySource ActivitySource = new("Products.Api.Consumer");

    public async Task Consume(ConsumeContext<Product> context)
    {
        using var activity = ActivitySource.StartActivity("ProcessProductChange");
        var product = context.Message;

        try
        {
            activity?.SetTag("product.id", product.Id);
            activity?.SetTag("product.name", product.Name);

            logger.LogInformation(
                "Received CDC event for Product: Id={ProductId}, Name={ProductName}, Price={Price}",
                product.Id,
                product.Name,
                product.Price
            );

            activity?.SetStatus(ActivityStatusCode.Ok);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            logger.LogError(ex, "Error processing CDC event");
            throw;
        }
    }
}