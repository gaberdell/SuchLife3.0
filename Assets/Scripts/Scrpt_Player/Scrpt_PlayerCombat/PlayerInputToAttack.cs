using UnityEngine;

//Note script assumes its attached to the player
public class PlayerInputToAttack : AbstractPlayerAttackGetter
{
    public override bool IsAttacking(Hand hand)
    {
        return InputHandler.Instance != null && InputHandler.Instance.IsAttacking(hand);
    }

    public override bool WasAttackPressed(Hand hand)
    {
        return InputHandler.Instance != null && InputHandler.Instance.WasAttackPressed(hand);
    }

    public override Vector2 AimDirection
    {
        get
        {
            InputHandler handler = InputHandler.Instance;
            if (handler == null || !handler.IsMouseEnabled || Camera.main == null)
            {
                return Vector2.zero;
            }

            Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(handler.GetMousePos());
            Vector2 dir = mouseWorld - (Vector2)transform.position;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.zero;
        }
    }
}