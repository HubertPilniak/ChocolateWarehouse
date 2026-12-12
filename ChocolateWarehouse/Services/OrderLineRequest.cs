namespace ChocolateWarehouse.Services
{
    public record OrderLineRequest(
        int ProductId,
        int Quantity);
}