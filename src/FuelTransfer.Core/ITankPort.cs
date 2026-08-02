namespace FuelTransfer.Core
{
    public interface ITankPort
    {
        string RuntimeId { get; }
        string ResourceType { get; }
        double Amount { get; }
        double Capacity { get; }
        bool IsValid { get; }

        bool CanTransferTo(ITankPort other);
        double TakeResource(double requestedAmount);
        double AddResource(double requestedAmount);
    }
}
