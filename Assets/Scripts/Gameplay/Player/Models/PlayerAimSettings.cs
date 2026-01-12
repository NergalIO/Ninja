namespace Ninja.Gameplay.Player.Models
{
    public readonly struct PlayerAimSettings
    {
        public readonly bool RotateTowardsPointer;
        public readonly float RotationSpeed;

        public PlayerAimSettings(bool rotateTowardsPointer, float rotationSpeed)
        {
            RotateTowardsPointer = rotateTowardsPointer;
            RotationSpeed = rotationSpeed;
        }
    }
}

