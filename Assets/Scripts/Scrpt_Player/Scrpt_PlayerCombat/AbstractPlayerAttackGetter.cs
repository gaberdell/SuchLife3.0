using UnityEngine;

public abstract class AbstractPlayerAttackGetter : MonoBehaviour
{
    //true while the hand's button is held
    public abstract bool IsAttacking(Hand hand);

    //true for exactly one frame when the hand's button goes down
    public abstract bool WasAttackPressed(Hand hand);

    //Unit vector from the player toward where they are aiming, or Vector2.zero if there is no aim
    public abstract Vector2 AimDirection { get; }
}