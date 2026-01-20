using UnityEngine;

[RequireComponent(typeof(Animator))]
public class CharacterAnimation : MonoBehaviour
{
    Animator animator;
    CharacterMovement movement;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    static readonly int RunningHash = Animator.StringToHash("Running");

    void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponentInParent<CharacterMovement>();

        if (movement == null)
        {
            Debug.LogError(
                "[CharacterAnimation] No CharacterMovement found in parent hierarchy.",
                this
            );
            enabled = false;
        }
    }

    void Update()
    {
        Vector3 vel = movement.Velocity;
        float horizontalSpeed = new Vector3(vel.x, 0, vel.z).magnitude;

        // NORMALIZA SEMPRE PELO RUN SPEED
        float normalizedSpeed = movement.runSpeed > 0
            ? horizontalSpeed / movement.runSpeed
            : 0f;

        normalizedSpeed = Mathf.Clamp01(normalizedSpeed);

        animator.SetFloat(SpeedHash, normalizedSpeed);


        animator.SetBool(GroundedHash, movement.IsGrounded);
        animator.SetFloat(VerticalVelocityHash, movement.VerticalVelocity);
        animator.SetBool(RunningHash, movement.IsRunning);
    }
}
