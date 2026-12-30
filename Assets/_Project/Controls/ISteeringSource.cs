namespace ShipSim.Controls
{
    /// <summary>
    /// Common contract implemented by Steering Wheel, Tilt/Gyro, and Arrow Paddle inputs.
    /// Returns -1 (Full Left / Port) .. 0 (Center) .. +1 (Full Right / Starboard).
    /// </summary>
    public interface ISteeringSource
    {
        float SteeringNormalized { get; }
        void Tick(float deltaTime);
        void ResetSteering();
    }
}
