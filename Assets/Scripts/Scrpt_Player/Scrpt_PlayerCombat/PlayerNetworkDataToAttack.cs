using UnityEngine;

public class PlayerNetworkDataToAttack : AbstractPlayerAttackGetter
{
    private readonly bool[] held = new bool[2];
    private readonly bool[] pressed = new bool[2];
    private Vector2 aimDirection = Vector2.zero;

    public override bool IsAttacking(Hand hand) => held[(int)hand];
    public override bool WasAttackPressed(Hand hand) => pressed[(int)hand];
    public override Vector2 AimDirection => aimDirection;

    //Call this from your attack packet's ExecuteSentBytes, like SetPlayerControlValues
    public void SetPlayerAttackValues(bool leftHeld, bool rightHeld, Vector2 aim)
    {
        if (leftHeld && !held[0]) pressed[0] = true;
        if (rightHeld && !held[1]) pressed[1] = true;

        held[0] = leftHeld;
        held[1] = rightHeld;
        aimDirection = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.zero;
    }

    private void LateUpdate()
    {
        pressed[0] = false;
        pressed[1] = false;
    }
}