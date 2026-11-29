public interface INetworkLagSimulatorService
{
    void SetSimulatedPing(int latencyMs, int jitterMs);
    void SetPacketLoss(float lossPercentage);
    void DisableSimulation();
    void EnableSimulation();
    bool IsEnabled { get; }
    int Ping { get; }
    int Jitter { get; }
    int PacketLoss { get; }
}
