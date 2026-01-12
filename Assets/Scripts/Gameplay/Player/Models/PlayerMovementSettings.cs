namespace Ninja.Gameplay.Player.Models
{
    public readonly struct PlayerMovementSettings
    {
        public readonly float WalkSpeed;
        public readonly float RunSpeed;
        public readonly float CrouchSpeed;
        public readonly float Acceleration;
        public readonly float Deceleration;

        public PlayerMovementSettings(float walkSpeed, float runSpeed, float crouchSpeed, float acceleration, float deceleration)
        {
            WalkSpeed = walkSpeed;
            RunSpeed = runSpeed;
            CrouchSpeed = crouchSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
        }

        public float MaxSpeed => RunSpeed;
    }
}

